using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public partial class SheetSync
{
    [Header("Personagens que os jogadores trazem")]
    [SerializeField] int chunkSize = 4 * 1024;
    [SerializeField] int chunksInFlight = 8;
    [SerializeField] float retrySeconds = 3f;
    [SerializeField] int maxOfferBytes = 2 * 1024 * 1024;

    class Upload
    {
        public int Number;
        public byte[] Buffer;
        public ChunkWindow Window;
        public float LastActivity;
    }

    readonly Dictionary<ulong, Upload> uploads = new Dictionary<ulong, Upload>();
    readonly List<SheetOffer> offers = new List<SheetOffer>();
    byte[] offered;
    string offeredName = "";
    int offerNumber;

    public IReadOnlyList<SheetOffer> Offers => offers;
    public string OfferedId { get; private set; } = "";

    void Update()
    {
        float now = Time.unscaledTime;
        foreach (KeyValuePair<ulong, Upload> pair in uploads)
        {
            if (now - pair.Value.LastActivity < retrySeconds) continue;
            pair.Value.LastActivity = now;
            pair.Value.Window.Restart();
            Pump(pair.Key, pair.Value);
        }
    }

    public void Offer(SheetEntry entry)
    {
        if (!IsSpawned || IsServer) return;

        byte[] bytes = SheetArchive.Write(entry.Sheet, entry.Portrait);
        if (bytes.Length > maxOfferBytes)
        {
            sheets.Announce("Essa ficha é grande demais para levar. Use um retrato menor.");
            return;
        }

        offered = bytes;
        offeredName = entry.Sheet.Name;
        OfferedId = entry.Id;
        OfferRpc(++offerNumber, bytes.Length);
        sheets.Announce($"\"{offeredName}\" enviado. Esperando o mestre aceitar.");
        Changed?.Invoke();
    }

    public void CancelOffer()
    {
        if (offered == null) return;
        CancelRpc();
        ForgetMyOffer();
        Changed?.Invoke();
    }

    public void Accept(SheetOffer offer)
    {
        if (!offers.Contains(offer)) return;
        if (IsTaken(offer))
        {
            Close(offer, SheetAnswer.Taken);
            return;
        }

        bool isNew = tokens.FindBySheet(offer.Sheet.Id) == null;
        if (isNew && !tokens.IsInPlay(tokens.ScreenSceneId))
        {
            sheets.Announce($"Volte para a cena do grupo para colocar {offer.Sheet.Name} na mesa.");
            return;
        }

        roster.TryGetPlayerId(offer.Client, out string playerId);
        tokens.BringSheet(offer.Sheet, offer.Portrait, playerId);
        Close(offer, SheetAnswer.Accepted);
    }

    public void Refuse(SheetOffer offer)
    {
        if (offers.Contains(offer)) Close(offer, SheetAnswer.Refused);
    }

    public bool IsUpdate(SheetOffer offer) => tokens.FindBySheet(offer.Sheet.Id) != null;

    bool IsTaken(SheetOffer offer)
    {
        TokenView token = tokens.FindBySheet(offer.Sheet.Id);
        if (token == null || !roster.TryGetPlayerId(offer.Client, out string playerId)) return false;
        return token.Data.ownerId != playerId && roster.NameOf(token.Data.ownerId).Length > 0;
    }

    void Close(SheetOffer offer, SheetAnswer answer)
    {
        offers.Remove(offer);
        AnswerRpc(offer.Number, answer, RpcTarget.Single(offer.Client, RpcTargetUse.Temp));
        Changed?.Invoke();
    }

    [Rpc(SendTo.Server)]
    void OfferRpc(int number, int length, RpcParams rpcParams = default)
    {
        ulong client = rpcParams.Receive.SenderClientId;
        if (!roster.TryGetPlayerId(client, out _)) return;

        RemoveOffer(client);
        if (length <= 0 || length > maxOfferBytes)
        {
            AnswerRpc(number, SheetAnswer.Invalid, RpcTarget.Single(client, RpcTargetUse.Temp));
            return;
        }

        var upload = new Upload
        {
            Number = number,
            Buffer = new byte[length],
            Window = new ChunkWindow(length, chunkSize),
            LastActivity = Time.unscaledTime
        };
        uploads[client] = upload;
        Pump(client, upload);
    }

    void Pump(ulong client, Upload upload)
    {
        if (upload.Window.TryTakeRange(chunksInFlight, out int first, out int count))
            AskPartsRpc(upload.Number, first, count, RpcTarget.Single(client, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void AskPartsRpc(int number, int first, int count, RpcParams rpcParams)
    {
        if (offered == null || number != offerNumber) return;

        for (int index = first; index < first + count && index * chunkSize < offered.Length; index++)
        {
            int offset = index * chunkSize;
            var part = new byte[Mathf.Min(chunkSize, offered.Length - offset)];
            Buffer.BlockCopy(offered, offset, part, 0, part.Length);
            PartRpc(number, index, part);
        }
    }

    [Rpc(SendTo.Server)]
    void PartRpc(int number, int index, byte[] part, RpcParams rpcParams = default)
    {
        ulong client = rpcParams.Receive.SenderClientId;
        if (!uploads.TryGetValue(client, out Upload upload) || upload.Number != number) return;
        if (!upload.Window.MarkReceived(index, part.Length)) return;

        Buffer.BlockCopy(part, 0, upload.Buffer, upload.Window.OffsetOf(index), part.Length);
        upload.LastActivity = Time.unscaledTime;
        if (!upload.Window.IsComplete)
        {
            Pump(client, upload);
            return;
        }

        uploads.Remove(client);
        AddOffer(client, upload);
    }

    void AddOffer(ulong client, Upload upload)
    {
        SheetContents contents = Read(upload.Buffer);
        roster.TryGetPlayerId(client, out string playerId);
        if (contents == null || playerId == null)
        {
            AnswerRpc(upload.Number, SheetAnswer.Invalid, RpcTarget.Single(client, RpcTargetUse.Temp));
            return;
        }

        CharacterSheet sheet = SheetLink.Unlinked(contents.Sheet);
        sheet.Kind = SheetKind.Character;
        var offer = new SheetOffer
        {
            Client = client,
            Number = upload.Number,
            PlayerName = roster.NameOf(playerId),
            Sheet = sheet,
            Portrait = sheets.CleanPortrait(contents.Portrait)
        };
        offers.Add(offer);
        if (IsTaken(offer)) Close(offer, SheetAnswer.Taken);
        else Changed?.Invoke();
    }

    [Rpc(SendTo.Server)]
    void CancelRpc(RpcParams rpcParams = default) => RemoveOffer(rpcParams.Receive.SenderClientId);

    [Rpc(SendTo.SpecifiedInParams)]
    void AnswerRpc(int number, SheetAnswer answer, RpcParams rpcParams)
    {
        if (offered == null || number != offerNumber) return;

        string text = answer == SheetAnswer.Accepted ? $"\"{offeredName}\" está na mesa."
            : answer == SheetAnswer.Refused ? $"O mestre não aceitou \"{offeredName}\" agora."
            : answer == SheetAnswer.Taken ? $"\"{offeredName}\" já está na mesa com outro jogador. Duplique a ficha para levar uma cópia."
            : $"O mestre não conseguiu abrir a ficha de \"{offeredName}\".";
        ForgetMyOffer();
        sheets.Announce(text);
        Changed?.Invoke();
    }

    void RemoveOffer(ulong client)
    {
        uploads.Remove(client);
        if (offers.RemoveAll(offer => offer.Client == client) > 0) Changed?.Invoke();
    }

    void ForgetMyOffer()
    {
        offered = null;
        OfferedId = "";
    }

    void ClearOffers()
    {
        uploads.Clear();
        offers.Clear();
        ForgetMyOffer();
    }
}
