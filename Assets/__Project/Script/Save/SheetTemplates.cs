public static class SheetTemplates
{
    public static CharacterSheet Create(SheetKind kind, SheetTemplate template)
    {
        bool isCharacter = kind == SheetKind.Character;
        var sheet = new CharacterSheet
        {
            Kind = kind,
            Name = isCharacter ? "Novo personagem" : "Novo monstro"
        };

        if (template == SheetTemplate.Dnd) FillDnd(sheet, isCharacter);
        else if (template == SheetTemplate.Cthulhu) FillCthulhu(sheet, isCharacter);
        return sheet;
    }

    static void FillDnd(CharacterSheet sheet, bool isCharacter)
    {
        AddAttributes(sheet, "10", "Força", "Destreza", "Constituição", "Inteligência", "Sabedoria", "Carisma", "Classe de Armadura");
        AddRoll(sheet, "Iniciativa", "1d20");
        AddRoll(sheet, "Ataque", "1d20");
        AddRoll(sheet, "Dano", "1d8");
        if (!isCharacter)
        {
            AddSections(sheet, "Ações", "Habilidades");
            return;
        }

        AddAttributes(sheet, "+2", "Proficiência");
        AddResource(sheet, "Dados de Vida", 1, 1);
        AddSections(sheet, "Perícias", "Equipamento", "Magias e habilidades");
    }

    static void FillCthulhu(CharacterSheet sheet, bool isCharacter)
    {
        AddAttributes(sheet, "50", "Força", "Constituição", "Tamanho", "Destreza", "Aparência", "Inteligência", "Poder", "Educação");
        AddRoll(sheet, "Teste", "1d100");
        AddRoll(sheet, "Dano", "1d3");
        if (!isCharacter)
        {
            AddRoll(sheet, "Perda de sanidade", "1d6");
            AddSections(sheet, "Ataques", "Descrição");
            return;
        }

        AddResource(sheet, "Sanidade", 50, 99);
        AddResource(sheet, "Pontos de magia", 10, 10);
        AddResource(sheet, "Sorte", 50, 99);
        AddSections(sheet, "Perícias", "Equipamento", "História");
    }

    static void AddAttributes(CharacterSheet sheet, string value, params string[] names)
    {
        foreach (string name in names) sheet.Attributes.Add(new SheetAttribute { Name = name, Value = value });
    }

    static void AddResource(CharacterSheet sheet, string name, int current, int max) =>
        sheet.Resources.Add(new SheetResource { Name = name, Current = current, Max = max });

    static void AddRoll(CharacterSheet sheet, string name, string formula) =>
        sheet.Rolls.Add(new SheetRoll { Name = name, Formula = formula });

    static void AddSections(CharacterSheet sheet, params string[] titles)
    {
        foreach (string title in titles) sheet.Sections.Add(new SheetSection { Title = title });
    }
}
