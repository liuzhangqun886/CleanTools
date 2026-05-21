#r "nuget: System.Data.SQLite.Core, 1.0.118"

using System;
using System.IO;
using System.Text;
using System.Data.SQLite;

// Register GBK encoding
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

var dbPath = @"data\FileTypes.db";
var folderFile = @"tools\SoftCnKiller2.85\Data\folder.txt";
var signFile = @"tools\SoftCnKiller2.85\Data\sign.txt";
var whiteFile = @"tools\SoftCnKiller2.85\Data\whitepath.txt";

Console.WriteLine("Starting import...");

// Read file with encoding detection
string ReadFile(string path)
{
    var bytes = File.ReadAllBytes(path);
    if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
    
    try
    {
        return new UTF8Encoding(false, true).GetString(bytes);
    }
    catch
    {
        return Encoding.GetEncoding("GBK").GetString(bytes);
    }
}

var folders = ReadFile(folderFile).Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
    .Where(l => !string.IsNullOrWhiteSpace(l) && !l.StartsWith("#")).ToList();
var signs = ReadFile(signFile).Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
    .Where(l => !string.IsNullOrWhiteSpace(l) && !l.StartsWith("#")).ToList();
var whites = File.Exists(whiteFile) 
    ? ReadFile(whiteFile).Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
        .Where(l => !string.IsNullOrWhiteSpace(l) && !l.StartsWith("#")).ToList()
    : new List<string>();

Console.WriteLine($"Folders: {folders.Count}, Signs: {signs.Count}, Whites: {whites.Count}");

using var conn = new SQLiteConnection($"Data Source={dbPath};Version=3;");
conn.Open();

using var trans = conn.BeginTransaction();

// Import folders
using (var cmd = conn.CreateCommand())
{
    cmd.CommandText = "INSERT OR REPLACE INTO RogueFolderPatterns (FolderName, Source, IsEnabled, UpdatedAt) VALUES (@name, 'online', 1, datetime('now'))";
    var param = cmd.Parameters.Add("@name", System.Data.DbType.String);
    
    foreach (var f in folders)
    {
        param.Value = f.Trim();
        cmd.ExecuteNonQuery();
    }
}

// Import signatures
using (var cmd = conn.CreateCommand())
{
    cmd.CommandText = "INSERT OR REPLACE INTO RogueSignatures (SignatureName, Source, IsEnabled, UpdatedAt) VALUES (@name, 'online', 1, datetime('now'))";
    var param = cmd.Parameters.Add("@name", System.Data.DbType.String);
    
    foreach (var s in signs)
    {
        param.Value = s.Trim();
        cmd.ExecuteNonQuery();
    }
}

// Import whitelist
using (var cmd = conn.CreateCommand())
{
    cmd.CommandText = "INSERT OR IGNORE INTO RogueWhitelist (PathPattern, Source, IsEnabled) VALUES (@path, 'online', 1)";
    var param = cmd.Parameters.Add("@path", System.Data.DbType.String);
    
    foreach (var w in whites)
    {
        param.Value = w.Trim();
        cmd.ExecuteNonQuery();
    }
}

// Update metadata
using (var cmd = conn.CreateCommand())
{
    cmd.CommandText = "INSERT OR REPLACE INTO RogueMetadata (Key, Value) VALUES ('LastUpdateTime', datetime('now'))";
    cmd.ExecuteNonQuery();
    
    cmd.CommandText = $"INSERT OR REPLACE INTO RogueMetadata (Key, Value) VALUES ('LastUpdateStats', 'Folders:{folders.Count},Signs:{signs.Count},White:{whites.Count}')";
    cmd.ExecuteNonQuery();
}

trans.Commit();

Console.WriteLine($"Import completed! Folders: {folders.Count}, Signs: {signs.Count}, Whites: {whites.Count}");
