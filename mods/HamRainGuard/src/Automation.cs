namespace HamRainGuard {
    // Test entry for the QA harness: call|HamRainGuard.Automation|Run|<step>
    public static class Automation {
        public static string Run(string step) {
            switch (step.Split('|')[0]) {
                case "hooks": return Plugin.HookFailures.Count == 0 ? "no failed hooks" : "ERROR failed hooks: " + string.Join(", ", Plugin.HookFailures);
                case "state": return RainGuard.State();
                default: return "ERROR unknown step " + step;
            }
        }
    }
}
