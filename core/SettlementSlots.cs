using System.Globalization;

namespace Tower.Core;

/// <summary>Numbered save files; slot zero remains the original installation save.</summary>
public sealed class SettlementSlots
{
    private const string Prefix="civilization-slot-";
    private const string Extension=".json";
    private const int MaxSlot=999;
    private readonly string folder;
    private string SelectionPath=>Path.Combine(folder,"active-settlement-v1.txt");

    public SettlementSlots(string folder) => this.folder=Path.GetFullPath(folder);

    public string SavePath(int slot)
    {
        if(slot is <0 or >MaxSlot)throw new ArgumentOutOfRangeException(nameof(slot));
        return Path.Combine(folder,slot==0?"civilization-v2.json":
            Prefix+slot.ToString(CultureInfo.InvariantCulture)+Extension);
    }

    public bool Exists(int slot)
    {
        var file=SavePath(slot);
        return File.Exists(file)||File.Exists(file+".bak");
    }

    public IReadOnlyList<int> List()
    {
        var slots=new SortedSet<int>{0};
        if(!Directory.Exists(folder))return slots.ToArray();
        foreach(var file in Directory.EnumerateFiles(folder,Prefix+"*"+Extension+"*"))
        {
            string name=Path.GetFileName(file);
            if(name.EndsWith(".bak",StringComparison.Ordinal))name=name[..^4];
            if(!name.EndsWith(Extension,StringComparison.Ordinal))continue;
            var number=name[Prefix.Length..^Extension.Length];
            if(TrySlot(number,out int slot) && slot!=0)slots.Add(slot);
        }
        return slots.ToArray();
    }

    private static bool TrySlot(string text,out int slot)
        => int.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out slot) &&
            slot is >=0 and <=MaxSlot && text==slot.ToString(CultureInfo.InvariantCulture);

    public int Active()
    {
        if(!File.Exists(SelectionPath)||new FileInfo(SelectionPath).Length>8)return 0;
        return TrySlot(File.ReadAllText(SelectionPath),out int slot) && Exists(slot)?slot:0;
    }

    public int Create(SettlementSession session,DateTimeOffset now)
    {
        Directory.CreateDirectory(folder);
        int next=List().Max()+1;
        if(next>MaxSlot)throw new InvalidOperationException("No settlement slots are available.");
        // The save store checks revision zero under its process lock and uses
        // atomic replacement, so a concurrent create never rewrites a slot.
        new SettlementSaveStore(SavePath(next)).Save(session,now,0);
        return next;
    }

    public void Select(int slot)
    {
        var path=SavePath(slot);
        if(!Exists(slot))throw new FileNotFoundException("Settlement slot is missing.");
        _=new SettlementSaveStore(path).Load()??throw new IOException("Settlement slot could not be opened.");
        string temp=SelectionPath+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                stream.Write(System.Text.Encoding.UTF8.GetBytes(slot.ToString(CultureInfo.InvariantCulture)));
                stream.Flush(flushToDisk:true);
            }
            File.Move(temp,SelectionPath,overwrite:true);
        }
        finally { if(File.Exists(temp))File.Delete(temp); }
    }
}
