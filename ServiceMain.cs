using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Configuration;
using System.Net.Sockets;
using System.Net.Mail;
using System.Text.RegularExpressions;
using System.IO;
using System.Net.Security;
using System.Globalization;

namespace ss
{
   public class ServiceMain
   {
      private volatile Boolean terminate;
      private Thread mainThread;
      private List<string> mailAdressen = new List<string>();
      private List<Observer> observers = new List<Observer>();
		public static DateTime WatchdogUhrzeit = DateTime.UtcNow;
      

      public void Start()
      {
         terminate = false;

         mainThread = new Thread(new ThreadStart(MainThread));
         mainThread.Start();
      }

      public void Stop()
      {
         terminate = true;
         if (!mainThread.Join(10000))
         {
            try
            {
               mainThread.Abort();
            }
            catch
            {
            }
         }
      }

      
      public void Init()
      {
         
         mailAdressen.Add("micha75x@gmx.de");
         mailAdressen.Add("ch.ko@gmx.de");
         mailAdressen.Add("x5000x@gmx.de");
         mailAdressen.Add("LeKersten@gmx.de");
         mailAdressen.Add("chrisigo@gmx.de");
			mailAdressen.Add("rosenknospe18@gmx.de");
         mailAdressen.Add("Laufmasche15Den@gmx.de");
			mailAdressen.Add("panyhose@gmx.de");
			mailAdressen.Add("ses444@gmx.de");
			mailAdressen.Add("sabierdm@gmx.de");
         mailAdressen.Add("silvie61@gmx.de");
         mailAdressen.Add("JessicaReuen@gmx.de");
         mailAdressen.Add("beamer5352002@gmx.de");
         //mailAdressen.Add("wr.kohler1965@gmail.com");
         
         
         
      }

      
      public void MainThread()
      {
         foreach(string mailAdresse in mailAdressen)
         {
            Observer observer = new Observer();
            //ObserverExt observer = new ObserverExt();
            
            observer.Init(mailAdresse);
            observer.Start();
            
            //observers.Add(observer);
         }
      
         while(!terminate)
         {  

				TimeSpan diff = DateTime.UtcNow.Subtract(ServiceMain.WatchdogUhrzeit);

				//TheSecretService.TheST.ZLog(ELF.INFO, "diff.Seconds = {0}", diff.TotalSeconds);

				if(diff.TotalSeconds > 300)
				{
					TheSecretService.TheST.ZLog(ELF.ERROR, "Kontrollierter Absturz damit der Dienst sich neu startet !");

					System.Environment.Exit(1);
				}

            Thread.Sleep(2000);
         }
         
         
      }
   }
}
