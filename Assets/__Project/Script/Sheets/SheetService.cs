using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class SheetService : MonoBehaviour
{
    [SerializeField] int portraitMaxSize = 512;

    SheetLibrary library;
    List<SheetEntry> entries = new List<SheetEntry>();

    public event Action Changed;
    public event Action<string> Notice;

    public IReadOnlyList<SheetEntry> Entries => entries;

    void Awake()
    {
        library = new SheetLibrary(Path.Combine(Application.persistentDataPath, FolderName()));
        entries = library.List();
    }

    static string FolderName()
    {
#if UNITY_EDITOR
        if (Application.dataPath.Contains("/Library/VP/")) return "Fichas (jogador virtual)";
#endif
        return "Fichas";
    }

    public void Announce(string message) => Notice?.Invoke(message);

    public SheetEntry Find(string id)
    {
        foreach (SheetEntry entry in entries)
            if (entry.Id == id) return entry;
        return null;
    }

    public SheetEntry Create(SheetKind kind, SheetTemplate template)
    {
        CharacterSheet sheet = SheetTemplates.Create(kind, template);
        return Try(() => library.Save(sheet, null), "Não foi possível criar a ficha.") ? Add(sheet, null) : null;
    }

    public void SaveAsModel(CharacterSheet source, byte[] portrait)
    {
        CharacterSheet model = SheetLink.Unlinked(source);
        model.Id = Guid.NewGuid().ToString();
        model.Version = 0;
        model.Kind = SheetKind.Creature;
        model.Status = SheetStatus.Active;
        model.Name = CopyNames.WithoutNumber(model.Name);
        model.Hp = model.MaxHp;
        if (!Try(() => library.Save(model, portrait), "Não foi possível guardar o modelo.")) return;

        Add(model, portrait);
        Notice?.Invoke($"\"{model.Name}\" guardado em NPCs e monstros.");
    }

    public bool Save(SheetEntry entry, CharacterSheet sheet, byte[] portrait)
    {
        if (!Try(() => library.Save(sheet, portrait), "Não foi possível guardar a ficha.")) return false;

        entry.Sheet = sheet;
        entry.Portrait = portrait;
        entry.FromBackup = false;
        RaiseChanged();
        return true;
    }

    public void FollowTable(CharacterSheet table, string tokenId)
    {
        SheetEntry entry = Find(table.Id);
        if (entry != null && entry.CanOpen && SheetLink.CanFollow(entry.Sheet, table, tokenId))
            KeepTableCopy(table, tokenId, entry.Portrait);
    }

    public void KeepTableCopy(CharacterSheet table, string tokenId, byte[] portrait)
    {
        CharacterSheet copy = SheetLink.Follow(table, tokenId);
        if (!Try(() => library.SaveAsIs(copy, portrait), "Não foi possível guardar a ficha.")) return;

        SheetEntry entry = Find(copy.Id);
        if (entry != null) entries.Remove(entry);
        Add(copy, portrait);
    }

    public bool DiffersFromTable(CharacterSheet table, string tokenId)
    {
        SheetEntry entry = Find(table.Id);
        return entry != null && (!entry.CanOpen || !SheetLink.IsFollowing(entry.Sheet, table, tokenId));
    }

    public byte[] CleanPortrait(byte[] portrait) =>
        portrait != null ? ImageLoader.MakePortrait(portrait, portraitMaxSize) : null;

    public SheetEntry Duplicate(SheetEntry entry)
    {
        CharacterSheet copy = null;
        return Try(() => copy = library.Duplicate(entry.Id), "Não foi possível duplicar a ficha.") ? Add(copy, entry.Portrait) : null;
    }

    public void Delete(SheetEntry entry)
    {
        if (!Try(() => library.Delete(entry.Id), "Não foi possível apagar a ficha.")) return;
        entries.Remove(entry);
        RaiseChanged();
    }

    public void Export(SheetEntry entry)
    {
        string name = entry.Sheet.Name;
        Try(() =>
        {
            if (FilePicker.SaveSheet(library.Export(entry.Id), SheetLibrary.FileNameOf(name)))
                Notice?.Invoke($"Ficha \"{name}\" exportada.");
        }, "Não foi possível exportar a ficha.");
    }

    public void PickFile(Action<SheetContents> picked)
    {
        FilePicker.PickSheet((bytes, _) =>
        {
            SheetContents contents = bytes != null ? Read(bytes) : null;
            if (contents != null) picked(contents);
        });
    }

    public SheetEntry Import(SheetContents contents, bool asCopy)
    {
        CharacterSheet sheet = null;
        if (!Try(() => sheet = library.Import(contents, asCopy), "Não foi possível importar a ficha.")) return null;

        Notice?.Invoke($"Ficha \"{sheet.Name}\" importada.");
        SheetEntry existing = Find(sheet.Id);
        if (existing != null) entries.Remove(existing);
        return Add(sheet, contents.Portrait);
    }

    public void PickPortrait(Action<byte[]> picked)
    {
        FilePicker.PickImage((bytes, _) =>
        {
            if (bytes == null) return;

            byte[] portrait = ImageLoader.MakePortrait(bytes, portraitMaxSize);
            if (portrait == null) Notice?.Invoke("Não foi possível abrir a imagem.");
            else picked(portrait);
        });
    }

    SheetContents Read(byte[] bytes)
    {
        try
        {
            SheetContents contents = SheetArchive.Read(bytes);
            contents.Portrait = CleanPortrait(contents.Portrait);
            return contents;
        }
        catch (SaveTooNewException e)
        {
            Notice?.Invoke(e.Message);
        }
        catch (SaveCorruptException)
        {
            Notice?.Invoke("Esse arquivo não é uma ficha válida.");
        }
        return null;
    }

    SheetEntry Add(CharacterSheet sheet, byte[] portrait)
    {
        var entry = new SheetEntry { Id = sheet.Id, Sheet = sheet, Portrait = portrait };
        entries.Add(entry);
        RaiseChanged();
        return entry;
    }

    void RaiseChanged()
    {
        SheetLibrary.Sort(entries);
        Changed?.Invoke();
    }

    bool Try(Action action, string problem)
    {
        try
        {
            action();
            BrowserBridge.KeepFiles();
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is SaveCorruptException || e is SaveTooNewException)
        {
            Debug.LogException(e);
            Notice?.Invoke(problem);
            return false;
        }
    }
}
