"""Read-only candidate inventory. Print relative paths, categories and line numbers only."""
import argparse, json, os, re
from pathlib import Path
RULES={
 'debug':r'\b(Debug|Trace|Console)\s*\.|#if\s+DEBUG|Debugger\.',
 'logging':r'ILogger|Serilog|NLog|LoggingUtility|Log(?:ger)?[._]|WriteTo\.|Log(?:Information|Warning|Error|Debug|Critical)\(',
 'exceptions':r'\bcatch\b|\bthrow\b|UnhandledException|UnobservedTaskException|FirstChanceException|ThreadException',
 'dialog':r'ErrorService|ErrorHandler|DialogService|MessageBox|ContentDialog|ShowError|InfoBar',
 'persistence':r'MySql|StoredProcedure|p_Status|p_ErrorMsg|Model_Dao_Result|Result<|ConnectionString',
 'sensitive-review':r'Exception\.ToString|ex\.ToString|StackTrace|Password|AccessToken|CommandText|Environment\.UserName',
 'diagnostics':r'ActivitySource|CorrelationId|Stopwatch|DiagnosticSource|Telemetry|Crash|EventLog',
 'startup':r'AddSingleton|AddScoped|AddTransient|OnLaunched|CreateHostBuilder|ConfigureServices|OnStartup',
 'fallback':r'Module_Mock|Fallback|CacheAge|Offline|Retry|CircuitBreaker',
 'feedback':r'Feedback|ReportProblem|BugReport|Suggestion'
}
def scan(root):
    compiled={k:re.compile(v,re.I) for k,v in RULES.items()}
    result={'projects':[], 'matches':[], 'unreadable':[]}
    def onerror(e):
        result['unreadable'].append(os.path.relpath(e.filename,root))
    for base,dirs,files in os.walk(root,onerror=onerror,followlinks=False):
        dirs[:]=sorted(d for d in dirs if d.lower() not in {'.git','.vs','bin','obj','packages','node_modules','mtm_feedback_kit','mtm-feedback-center','artifacts','testresults'} and not (Path(base)/d).is_symlink())
        for name in sorted(files):
            path=Path(base)/name
            rel=path.relative_to(root).as_posix()
            if path.is_symlink(): continue
            if path.suffix.lower() in {'.csproj','.sln','.slnx','.vbproj'}:result['projects'].append(rel)
            if path.suffix.lower() not in {'.cs','.xaml','.vb','.csproj','.props','.config','.axaml'}:continue
            hits={}
            try:
                with path.open(encoding='utf-8-sig') as f:
                    for i,line in enumerate(f,1):
                        for category,rule in compiled.items():
                            if rule.search(line):hits.setdefault(category,[]).append(i)
            except (OSError,UnicodeError):
                result['unreadable'].append(rel)
            if hits:result['matches'].append({'file':rel,'lines':hits})
    return result
if __name__=='__main__':
    arg=argparse.ArgumentParser()
    arg.add_argument('repo',type=Path)
    root=arg.parse_args().repo.resolve(strict=True)
    if not root.is_dir():arg.error('Expected a repository directory')
    print(json.dumps(scan(root),indent=2))
