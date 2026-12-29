using System;
using System.IO;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.TwoDimension;
using EngineImage=TaleWorlds.Engine.Texture;

namespace YiGuMuster
{
    // One private sheet per resource depot. The book has solid ink/paper base
    // layers too: a missing optional illustration never disables the commands.
    internal sealed class FolioArt:ITwoDimensionResourceContext
    {
        internal const string Category="ui_ygm_folio28";
        private const string FileName=Category+"_1.png";
        private readonly string folder;
        private FolioArt(string path){folder=path;}
        internal static string Folder(string assembly)
        {
            return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(assembly),"..","..","GUI","Folio"));
        }
        internal static bool Load()
        {
            SpriteCategory sheet=null;
            try
            {
                if(!UIResourceManager.SpriteData.SpriteCategories.TryGetValue(Category,out sheet))
                    throw new InvalidDataException("Missing roster sprite data.");
                if(!sheet.IsLoaded)
                {
                    string path=Folder(typeof(FolioArt).Assembly.Location);
                    if(!File.Exists(Path.Combine(path,FileName)))throw new FileNotFoundException(FileName);
                    sheet.Load(new FolioArt(path),UIResourceManager.ResourceDepot);
                }
                if(sheet.SpriteSheets.Count!=1 || sheet.SpriteSheets[0]==null || !sheet.SpriteSheets[0].IsValid)
                    throw new InvalidDataException("Roster sheet not ready.");
                return true;
            }
            catch(Exception ex)
            {
                if(sheet!=null && sheet.IsLoaded)try{sheet.Unload();}catch(Exception e){Debug.Print("[YiGuMuster] Atlas cleanup "+e.Message);}
                Debug.Print("[YiGuMuster] Plain book: "+ex.Message);
                return false;
            }
        }
        public Texture LoadTexture(ResourceDepot depot,string key)
        {
            if(!String.Equals(Path.GetFileName(key),Category+"_1",StringComparison.Ordinal))
                throw new InvalidDataException("Unexpected roster sheet.");
            var img=EngineImage.LoadTextureFromPath(FileName,folder+Path.DirectorySeparatorChar);
            if(img==null || !img.IsValid)img=EngineImage.CreateFromMemory(File.ReadAllBytes(Path.Combine(folder,FileName)));
            if(img==null || !img.IsValid)throw new InvalidDataException("Cannot read "+FileName);
            img.Name=Category+"_1";
            img.SetTextureAsAlwaysValid();
            img.PreloadTexture(true);
            return new Texture(new EngineTexture(img));
        }
    }
}
