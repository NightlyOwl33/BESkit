Register-ArgumentCompleter -Native -CommandName beskit -ScriptBlock {
 param($wordToComplete,$commandAst,$cursorPosition)
 $choices = @('--help','--version','--path','--dry-run') + @(& beskit --commands)
 $choices | Where-Object { $_ -like "$wordToComplete*" } | ForEach-Object { [System.Management.Automation.CompletionResult]::new($_,$_, 'ParameterValue',$_) }
}
