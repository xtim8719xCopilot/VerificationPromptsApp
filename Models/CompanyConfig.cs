namespace VerificationPromptsApp.Models;

public class CompanyConfig
{
    public string CompanyCode { get; set; } = "";
    public List<PromptConfig> Prompts { get; set; } = new();
}
