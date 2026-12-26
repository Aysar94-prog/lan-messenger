namespace LanMessenger;

// Per-device appearance choices. Kept beside, not inside, the encrypted message store: it holds a
// theme name and conversation ids only, and losing or damaging it never affects messages.
sealed class UiPreferences
{
    readonly string path;
    readonly HashSet<string> pinned=[],muted=[];
    public ThemeMode Theme{get;private set;}
    public UiPreferences(string directory)
    {
        path=Path.Combine(directory,"ui-preferences.txt");
        try{
            foreach(var line in File.Exists(path)?File.ReadAllLines(path):[]){
                var a=line.Split('\t');if(a.Length!=2)continue;
                if(a[0]=="theme"&&Enum.TryParse<ThemeMode>(a[1],out var mode)&&Enum.IsDefined(mode))Theme=mode;
                else if(a[0]=="pin"&&Guid.TryParse(a[1],out _))pinned.Add(a[1]);
                else if(a[0]=="mute"&&Guid.TryParse(a[1],out _))muted.Add(a[1]);
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public bool Pinned(string id)=>pinned.Contains(id);
    public bool Muted(string id)=>muted.Contains(id);
    public void SetTheme(ThemeMode mode){Theme=mode;Save();}
    public void TogglePin(string id){if(!pinned.Remove(id))pinned.Add(id);Save();}
    public void ToggleMute(string id){if(!muted.Remove(id))muted.Add(id);Save();}
    public void Forget(string id){if(pinned.Remove(id)|muted.Remove(id))Save();}
    public void ForgetAll(){if(pinned.Count+muted.Count==0)return;pinned.Clear();muted.Clear();Save();}
    void Save()
    {
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);var temp=path+".tmp";
            File.WriteAllLines(temp,[$"theme\t{Theme}",..pinned.Select(x=>"pin\t"+x),..muted.Select(x=>"mute\t"+x)]);File.Move(temp,path,true);
        }catch(IOException){}catch(UnauthorizedAccessException){} // The choice still applies until exit.
    }
}
