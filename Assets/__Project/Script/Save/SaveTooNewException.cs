using System;

public class SaveTooNewException : Exception
{
    public int Format { get; }

    public SaveTooNewException(int format, string what = "Esta mesa")
        : base($"{what} foi salva por uma versão mais nova do jogo (formato {format}). Atualize o jogo para abrir.")
    {
        Format = format;
    }
}
