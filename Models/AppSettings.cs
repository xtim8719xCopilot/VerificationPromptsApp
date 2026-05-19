namespace VerificationPromptsApp.Models;

public class AppSettings
{
    public string ConnectionString { get; set; } = "";
    public List<PromptConfig> Prompts { get; set; } = new();
}
