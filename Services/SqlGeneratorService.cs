using System.Text;
using VerificationPromptsApp.Models;

namespace VerificationPromptsApp.Services;

public class SqlGeneratorService
{
    // Full SQL for display/copy — includes USE and GO for SSMS compatibility
    public string GeneratePreview(List<PromptConfig> prompts)
    {
        var sb = new StringBuilder();
        sb.AppendLine("USE [Weighmaster]");
        sb.AppendLine("GO");
        sb.AppendLine();
        sb.Append(GenerateForExecution(prompts));
        sb.AppendLine();
        sb.AppendLine("GO");
        return sb.ToString();
    }

    // Bare ALTER PROCEDURE — no USE, no GO — safe to execute via SqlClient
    public string GenerateForExecution(List<PromptConfig> prompts)
    {
        var sb = new StringBuilder();

        sb.AppendLine("ALTER PROCEDURE [dbo].[spGetNextVerifyPrompt]");
        sb.AppendLine("    @CurrentPrompt  nvarChar(50),");
        sb.AppendLine("    @PromptValue    nvarChar(50),");
        sb.AppendLine("    @CompanyCode    nvarChar(50),");
        sb.AppendLine("    @NextPrompt     nvarChar(50)  OUTPUT,");
        sb.AppendLine("    @NextPromptType int           OUTPUT,");
        sb.AppendLine("    @NextPromptText nvarchar(50)  OUTPUT");
        sb.AppendLine("AS");
        sb.AppendLine("BEGIN");
        sb.AppendLine("    --@NextPromptType:  None=0  Alpha=1  Numeric=2  List=3");
        sb.AppendLine("    SET NOCOUNT ON;");
        sb.AppendLine();

        AppendPromptChain(sb, prompts, "    ");

        sb.AppendLine("END");
        return sb.ToString();
    }

    private static void AppendPromptChain(StringBuilder sb, List<PromptConfig> prompts, string indent)
    {
        if (prompts.Count == 0)
        {
            AppendDone(sb, indent);
            return;
        }

        for (int i = 0; i < prompts.Count; i++)
        {
            var    prompt       = prompts[i];
            string currentValue = i == 0 ? "" : prompts[i - 1].PromptName;
            string kw           = i == 0 ? "if" : "else if";

            sb.AppendLine($"{indent}{kw} (@CurrentPrompt = '{Esc(currentValue)}')");
            sb.AppendLine($"{indent}begin");
            sb.AppendLine($"{indent}    Set @NextPrompt     = '{Esc(prompt.PromptName)}';");
            sb.AppendLine($"{indent}    set @NextPromptType = {prompt.PromptType};");
            sb.AppendLine($"{indent}    set @NextPromptText = '{Esc(prompt.DisplayText)}';");

            if (prompt.PromptType == 3)
                sb.AppendLine($"{indent}    select [Code], [Description] from [{prompt.PromptName}] where [CompanyCode] = @CompanyCode order by [Description]");
            else
                sb.AppendLine($"{indent}    select top(0) '' as [Code], '' as [Description]");

            sb.AppendLine($"{indent}end");
        }

        sb.AppendLine($"{indent}else");
        sb.AppendLine($"{indent}begin");
        AppendDone(sb, indent + "    ");
        sb.AppendLine($"{indent}end");
    }

    private static void AppendDone(StringBuilder sb, string indent)
    {
        sb.AppendLine($"{indent}Set @NextPrompt     = '';");
        sb.AppendLine($"{indent}set @NextPromptText = '';");
        sb.AppendLine($"{indent}set @NextPromptType = 0;");
        sb.AppendLine($"{indent}select top(0) '' as [Code], '' as [Description]");
    }

    private static string Esc(string? value) => value?.Replace("'", "''") ?? "";
}
