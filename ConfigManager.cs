using System;
using System.Collections.Generic;
using System.Text;
using System.IO;

namespace ss
{
   class ConfigManager
   {
      private string executionDirectory;
      private static ConfigManager config = null;

      public static string ConnectionString = "Data Source=WIN11CG;Initial Catalog=SS_STATISTIK;User ID=sa;Password=CGProjekt71;Pooling=True;Connect Timeout=10;Application Name=SecretService;Current Language=German";

      public string ExecutionDirectory
      {
         get { return executionDirectory; }
      }
      
      private ConfigManager()
      {
         try
         {

            AssemblyInfoWrapper iw = new AssemblyInfoWrapper();
            executionDirectory = Path.GetDirectoryName(iw.ExecutionPath);
         }
         catch
         {            
         } 
      }

      public static ConfigManager GetSingleton()
      {
         if (config == null)
         {
            config = new ConfigManager();
         }
         
         return config;
      }
   }
}
