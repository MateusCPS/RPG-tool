using System;

public class SaveCorruptException : Exception
{
    public SaveCorruptException(string message, Exception inner) : base(message, inner) { }
}