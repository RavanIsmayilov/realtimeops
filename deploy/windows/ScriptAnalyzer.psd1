@{
    Severity = @('Error', 'Warning')
    ExcludeRules = @(
        # Test-Smoke.ps1 takes the password of a demo account.
        'PSAvoidUsingPlainTextForPassword', 'PSAvoidUsingUsernameAndPasswordParams',
        # The scripts are for people at a console, who see the progress.
        'PSAvoidUsingWriteHost',
        # Private helpers of Deploy-Release.ps1 and Install-Server.ps1.
        'PSUseShouldProcessForStateChangingFunctions',
        # The rule does not see that a function uses a parameter of the script.
        'PSReviewUnusedParameter',
        # Common.ps1 defines names that other scripts use.
        'PSUseDeclaredVarsMoreThanAssignments'
    )
}
