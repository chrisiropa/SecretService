using System;
using System.Collections.Generic;
using System.Text;
using System.Configuration;
using System.Threading;
using System.IO;
using System.Reflection;

namespace ss
{
   public class TheSecretService
   {
      public static TheSecretService TheST = null;
      //private string emergencyLogFile;      
      private Logging logging = new Logging();
      private ServiceMain serviceMain = new ServiceMain();
      
      public TheSecretService()
      {
         TheSecretService.TheST = this;
      }

      
      private void InitThread()
      {
         logging.Run();
         
         
         serviceMain.Init();
         
         serviceMain.Start();
      }

      
   
      public void Start()
      {
         new Thread(new ThreadStart(InitThread)).Start();
      
         Thread.Sleep(1000);
      }

      public void Stop()
      {
         TheSecretService.TheST.ZLog(ELF.INFO, "ServiceMain wird beendet...");      
         
         serviceMain.Stop();

         TheSecretService.TheST.ZLog(ELF.SUCCESS, "SUCCESS !");
      
      
         TheSecretService.TheST.ZLog(ELF.INFO, "Logging wird beendet...");      
         
         logging.Stop();

         TheSecretService.TheST.ZLog(ELF.SUCCESS, "SUCCESS !");
      }

      public void ZLog(ELF logFlags, string formatString, params object[] paramObjects)
      {
         string threadInfo = string.Format("{0}:{1}", Thread.CurrentThread.Name, Thread.CurrentThread.ManagedThreadId);
         LogEintrag logEintrag = new LogEintrag(logFlags, string.Format(formatString, paramObjects), DateTime.Now, threadInfo);
         
         logging.Log(logEintrag);
      }

      public static TheSecretService GetSingleton()
      {
         return TheST;
      }
   }
}
