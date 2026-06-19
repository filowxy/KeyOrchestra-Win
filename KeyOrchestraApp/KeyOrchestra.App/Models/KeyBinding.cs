namespace KeyOrchestra.App.Models;

public enum BindingType
{
    Program,
    Url,
    Mixed
}

public class KeyBinding
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public List<string> Keys { get; set; } = new();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public BindingType Type { get; set; } = BindingType.Program;
    public List<string> Programs { get; set; } = new();
    public string? Url { get; set; }

    public KeyBinding Clone()
    {
        return new KeyBinding
        {
            Id = Guid.NewGuid().ToString("N"),
            Keys = new List<string>(Keys),
            Name = Name,
            Description = Description,
            Type = Type,
            Programs = new List<string>(Programs),
            Url = Url
        };
    }

    public string GetKeyDisplay()
    {
        return string.Join("+", Keys.Select(k => FormatKey(k)));
    }

    public static string FormatKey(string key)
    {
        return key switch
        {
            "Control" => "Ctrl",
            "Meta" => "Win",
            "LWin" => "Win",
            "RWin" => "Win",
            "LControl" => "Ctrl",
            "RControl" => "Ctrl",
            "LShift" => "Shift",
            "RShift" => "Shift",
            "LAlt" => "Alt",
            "RAlt" => "Alt",
            "LMenu" => "Alt",
            "RMenu" => "Alt",
            "Oemcomma" => ",",
            "OemPeriod" => ".",
            "OemMinus" => "-",
            "Oemplus" => "=",
            "OemQuestion" => "/",
            "OemSemicolon" => ";",
            "OemQuotes" => "'",
            "OemOpenBrackets" => "[",
            "OemCloseBrackets" => "]",
            "OemPipe" => "\\",
            "Oemtilde" => "`",
            "D0" => "0", "D1" => "1", "D2" => "2", "D3" => "3", "D4" => "4",
            "D5" => "5", "D6" => "6", "D7" => "7", "D8" => "8", "D9" => "9",
            "Space" => "Space",
            "Return" => "Enter",
            "Escape" => "Esc",
            "PageUp" => "PgUp",
            "PageDown" => "PgDn",
            "PrintScreen" => "PrtSc",
            _ => key.Length == 1 ? key.ToUpper() : key
        };
    }
}