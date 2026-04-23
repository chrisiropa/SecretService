using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Configuration;
using System.Net.Sockets;
using System.Net.Mail;
using System.Net;
using System.Text.RegularExpressions;
using System.IO;
using System.Net.Security;
using System.Globalization;
using SS;

namespace ss
{
   /*
   IMAP Befehle
   
   $ LOGIN x5000x@gmx.de Kreta1995

   a0 STATUS INBOX (MESSAGES UNSEEN RECENT)

   a1 SELECT INBOX
   a2 store 2 +flags \deleted
   a3 expunge
   a4 SELECT INBOX
   */

   public class Observer
   {
      private int lastTwitteredUId = 0;
      private PrefixBuilder prefixBuilder = new PrefixBuilder();      
      private volatile Boolean terminate;
      private Thread observerThread;   
      private TcpClient tcpc = null;
      private SslStream ssl = null;
      private StringBuilder sb = new StringBuilder();
      private byte[] dummy;
      
      private string mailAdresse = "";
      private string password = "Kreta1995";
      private string passwordLaufmasche = "Kreta1995!";
      private string passwordJessicaReuen = "Kreta1995!!!";
      private string passwordX = "Januar1971!";
      private const string imapServer = "imap.gmx.net";
      private const int imapPort = 993;
      
      //Temporäre Variablen
      private string command = "";
      private string response = "";
      
      private static object lockObject = new object();
      
      private List<string> responseLines = new List<string>();


      public void Start()
      {
         terminate = false;

         observerThread = new Thread(new ThreadStart(ObserverThread));
         observerThread.Start();
      }

      public void Init(string mailAdresse)
      {
         this.mailAdresse = mailAdresse;
      }

      public void ObserverThread()
      {
         while (!terminate)
         {
            lock(lockObject)
            {
               try
               {
                  TheSecretService.TheST.ZLog(ELF.INFO, "{0}: Start Überwachung", mailAdresse);

						ServiceMain.WatchdogUhrzeit = DateTime.UtcNow;

                  if (Do())
                  {
                     //Wenn er was gefunden hat, sofort wieder abfragen. Vielleicht sind es ja mehrere.
                     TheSecretService.TheST.ZLog(ELF.INFO, "{0}: Neue Mail", mailAdresse);
                     Thread.Sleep(10000);
                     continue;
                  }

                  TheSecretService.TheST.ZLog(ELF.INFO, "{0}: Stop Überwachung", mailAdresse);
               }
               catch
               {
               }
            }

            for (int i = 0; i < 180; i++)
            {
               Thread.Sleep(1000);
               if (terminate)
               {
                  break;
               }
            }
         }
      }
      
      private Boolean Connect()
      {
         try
         {
				TheSecretService.TheST.ZLog(ELF.INFO, "{0}: POS 01", mailAdresse);

            tcpc = new TcpClient(imapServer, imapPort);

				TheSecretService.TheST.ZLog(ELF.INFO, "{0}: POS 02", mailAdresse);

				ssl = new SslStream(tcpc.GetStream(), true);

				TheSecretService.TheST.ZLog(ELF.INFO, "{0}: POS 03", mailAdresse);

            ssl.AuthenticateAsClient(imapServer);

				TheSecretService.TheST.ZLog(ELF.INFO, "{0}: POS 04", mailAdresse);
            
            string connectResponse = SendAndReceive("");

				
            TheSecretService.TheST.ZLog(ELF.INFO, "{0}: Connect Response =  {1}", mailAdresse, connectResponse);
         }
         catch(Exception e)
         {
            TheSecretService.TheST.ZLog(ELF.WARNING, "{0}: Fehler beim Verbinden zu {1} -> {2}", mailAdresse, imapServer, e.Message);
            return false;
         }
         
         return true;
      }

      private Boolean Login()
      {
         string pswd = password;

         if(mailAdresse.Contains("x5000x"))
         {
            pswd = passwordX;
         } 
         if(mailAdresse.Contains("JessicaReuen"))
         {
            pswd = passwordJessicaReuen;
         }
         if(mailAdresse.Contains("aufmasche"))
         {
            pswd = passwordLaufmasche;
         }


         prefixBuilder.Reset();

                  
         try
         {
            command = string.Format("{0} login {1} {2}\r\n",prefixBuilder.NextPrefix, mailAdresse, pswd);
            response = SendAndReceive(command);

            command = string.Format("{0} list \"\" \"*\"\r\n", prefixBuilder.NextPrefix);
            response = SendAndReceive(command);
            

            if (response.Contains("NO please login first"))
            {
               TheSecretService.TheST.ZLog(ELF.WARNING, "{0}: Fehler beim Login zu {1}", mailAdresse, imapServer);
               return false;
            }
         }
         catch(Exception e)
         {
            TheSecretService.TheST.ZLog(ELF.WARNING, "{0}: Fehler beim Login zu {1} -> {2}", mailAdresse, imapServer, e.Message);
            return false;
         }
         
         return true;
      }

      private List<string> ListUnseen(string folder)
      {
         List<string> unseenUIDs = new List<string>();
         
         try
         {
            command = string.Format("{0} select {1}\r\n", prefixBuilder.NextPrefix, folder);
            response = SendAndReceive(command);
            
            if(response.ToLower().Contains("unknown"))
            {
               TheSecretService.TheST.ZLog(ELF.WARNING, "{0}: Unseen list failed -> unbekannter Ordner -> {1}", mailAdresse, folder);
               return null;
            }
            
            command = string.Format("{0} uid search unseen\r\n", prefixBuilder.NextPrefix);
            response = SendAndReceive(command);
            
            //response enthält im Erfolgsfall etwa sowas:
            //* SEARCH 2445 2446 2447
            //a004 OK UID SEARCH completed
            
            string [] parts = response.Split(' ', '\n', '\r');
            
            foreach(string part in parts)
            {
               try
               {
                  int potentialUID = Convert.ToInt32(part);
                  unseenUIDs.Add(potentialUID.ToString());
               }
               catch
               {
               }
            }
         }
         catch(Exception e)
         {
            TheSecretService.TheST.ZLog(ELF.WARNING, "{0}: Unseen list failed -> {1}", mailAdresse, e.Message);
            return null;
         }
         
         if(unseenUIDs.Count == 0)
         {
            TheSecretService.TheST.ZLog(ELF.INFO, "{0}: Keine neuen Mails", mailAdresse);
         }
         else
         {
            TheSecretService.TheST.ZLog(ELF.INFO, "{0}: {1} neue Mails", mailAdresse, unseenUIDs.Count);
         }
         
         
         return unseenUIDs;
      }
      
      private void CheckUnseen(List<string> unseenUIDs)
      {
         
         //Alle holen und sehen ob sie gelöscht werden können
         
         foreach(string uID in unseenUIDs)
         {         
            try
            {         
               command = string.Format("{0} uid fetch {1} body.peek[header]\r\n", prefixBuilder.NextPrefix, uID);
               response = SendAndReceive(command);

               Mail mail = new Mail(responseLines, uID);

               
               /*
               //Nicht den Text holen. Führt bei großen Bildern zu Absturz des Programms !
               command = string.Format("{0} uid fetch {1} body.peek[text]\r\n", prefixBuilder.NextPrefix, uID);
               response = SendAndReceive(command);
               mail.AddText(responseLines);
               */
               
               if(mailAdresse.Contains("x5000x"))
               {
                  if(mail.X5000xDefinitivSpam())
                  {
                     Kill(uID, mail.From, mailAdresse, ELF.KILL_ALL);
                  }
               }
               else if(mail.Spam())
               {
                  Kill(uID, mail.From, mailAdresse, ELF.KILL_PART);
               }
               else
               {
                  if(mailAdresse != "chrisigo@gmx.de")
                  {
                     if(Convert.ToInt32(uID) > lastTwitteredUId)
                     {
                        if(Twitter(mail.From, uID))
                        {
                           lastTwitteredUId = Convert.ToInt32(uID);
                        }
                     }
                  }
               }

               
            }
            catch
            {
            }
         }
         
      }

      private void Rescue(Mail mail)
      {
         
      }

      
      private Boolean Logout()
      {
         try
         {
            TheSecretService.TheST.ZLog(ELF.INFO, "Logout");

            command = string.Format("{0} logout\r\n", prefixBuilder.NextPrefix);

            response = SendAndReceive(command);

            if (!response.ToLower().Contains("completed"))
            {
               TheSecretService.TheST.ZLog(ELF.WARNING, "{0}: Logout failed", mailAdresse);
               return false;
            }            
         }
         catch(Exception e)
         {
            TheSecretService.TheST.ZLog(ELF.WARNING, "{0}: Logout failed -> {1}", mailAdresse, e.Message);
            return false;
         }
         
         return true;
      }

      private Boolean Do()
      {
         Boolean regularMails = false;

         try
         {
            
            if(!Connect())
            {
               return false;
            }

            TheSecretService.TheST.ZLog(ELF.SUCCESS, "{0}: Verbunden mit {1}", mailAdresse, imapServer);
            
            
            if(!Login())
            {
               return false;
            }

            TheSecretService.TheST.ZLog(ELF.SUCCESS, "{0}: Erfolgreich eingeloggt", mailAdresse);

            
            List<string> unseenUIDs = ListUnseen("INBOX");
            if (unseenUIDs == null)
            {
               return false;
            }
            
            CheckUnseen(unseenUIDs);
            
            
            if(!Logout())
            {
               return false;
            }

            TheSecretService.TheST.ZLog(ELF.SUCCESS, "{0}: Logout success", mailAdresse);

         }
         catch (Exception ex)
         {
            TheSecretService.TheST.ZLog(ELF.INFO, "LOGOUT FAILED = {0}", ex.Message);
         }
         finally
         {
            if (ssl != null)
            {
               ssl.Close();
               ssl.Dispose();
            }
            if (tcpc != null)
            {
               tcpc.Close();
            }
         }

         return regularMails;
      }

      

      

      

      private DateTime ExtractDate(string text)
      {
         /*
         *  17 FETCH (BODY[HEADER.FIELDS (SUBJECT DATE FROM)] {105}
            From: mailings@gmxnet.de
            Date: Tue, 25 Mar 2014 09:36:25 +0100
            Subject: sonhausen@gmx.d - AAA - BBB)
         */
         try
         {
            try
            {

               string[] parts = text.Split(new string[] { "Date:" }, StringSplitOptions.None);
               parts = parts[1].Split(Convert.ToChar(13));
               string dateString = parts[0];
               DateTime date = ParseAsUniversalDateTime(dateString);

               date = date.ToLocalTime();

               return date;
            }
            catch
            {
            }
         }
         catch
         {
         }

         return DateTime.Now;
      }

      private void Kill(string uid, string absender, string empfaenger, ELF logFlags)
      {
         try
         {
            command = string.Format("{0} uid store {1} +flags \\deleted\r\n", prefixBuilder.NextPrefix, uid);
            response = SendAndReceive(command);

            command = string.Format("{0} expunge\r\n", prefixBuilder.NextPrefix);
            response = SendAndReceive(command);
         }
         catch
         {
         }

         if(logFlags == ELF.KILL_ALL)
         {
            TheSecretService.TheST.ZLog(logFlags, "KILL__ALL -> Absender = {0}      Empfänger = {1}", absender, empfaenger);
            DatabaseUpdate(absender, empfaenger, 1);
         }
         else if(logFlags == ELF.KILL_PART)
         {
            TheSecretService.TheST.ZLog(logFlags, "KILL_PART -> Absender = {0}      Empfänger = {1}", absender, empfaenger);
            DatabaseUpdate(absender, empfaenger, 0);
         }
      }

      private void DatabaseUpdate(string absender, string empfaenger, int killArt)
      {
         string statement = string.Format("insert into PROD_STATISTIK (Absender, Empfaenger, KillArt) select '{0}', '{1}', {2}", absender, empfaenger, killArt);

         try
         {
            SqlExecute sqlExecute = new SqlExecute(ConfigManager.ConnectionString, statement);
            sqlExecute.Execute();
         }
         catch(Exception e)
         {
            TheSecretService.TheST.ZLog(ELF.ERROR, "Datenbankfehler -> {0} Statement = {1}", e.Message, statement);
         }
      }

      private Boolean Twitter(string from, string uID)
      {
         //Am 07.10.2016 abgeschaltet, damit keine Benachrichtigung mehr an CG geht....
         return true;
      }

      
      private string SendAndReceive(string command)
      {
         TheSecretService.TheST.ZLog(ELF.INFO, "{0}: Kommando ausführen -> {1}", mailAdresse, command);
         
         string response = "";
         responseLines = new List<string>();

         try
         {
            if (command != "")
            {
               if (tcpc.Connected)
               {
                  dummy = Encoding.ASCII.GetBytes(command);

                  ssl.Write(dummy, 0, dummy.Length);

               }
               else
               {
                  throw new ApplicationException("TCP CONNECTION DISCONNECTED");
               }
            }

            ssl.Flush();

            response = "";

            do
            {
               string line = ReadLine(ssl);
               
               if(line == "INFINITE")
               {
                  response = "INFINITE";
                  throw new Exception("INFINITE");
               }  
               
               response += line;
               
               responseLines.Add(line.Replace("\n", "").Replace("\r", ""));
               
               if(command == "")
               {
                  break;
               }

               if (line.StartsWith(string.Format("{0} OK", prefixBuilder.CurrentPrefix)))
               {
                  break;
               }
               

               if (line.StartsWith(string.Format("{0} NO", prefixBuilder.CurrentPrefix)))
               {
                  break;
               }

               if (line.StartsWith(string.Format("{0} BAD", prefixBuilder.CurrentPrefix)))
               {
                  break;
               }
            }
            while (true);
            
            TheSecretService.TheST.ZLog(ELF.INFO, "{0}: Response -> {1}", mailAdresse, response);

            return response;

         }
         catch (Exception ex)
         {
            TheSecretService.TheST.ZLog(ELF.ERROR, "SCHWERER FEHLER {0}:", ex.Message);
            TheSecretService.TheST.ZLog(ELF.ERROR, "bei KOmmando {0}:", command);
            Thread.Sleep(1000);
            throw new Exception(string.Format("SendAndReceive", ex.Message));
         }
      }

      private string ReadLine(SslStream ssl)
      {
         char c;
         string line = "";
         
         do 
         {
            c = (char) ssl.ReadByte();
            
            if(c == '\r')
            {
               line += c;
               c = (char)ssl.ReadByte();
               line += c;
               break;
            }
            
            line += c;
            
            if(line.Length > 5000)
            {
               line = "INFINITE";
               TheSecretService.TheST.ZLog(ELF.ERROR, "Abbruch wegen Endlosschleife..."); 
               break;
            }
         }
         while(true);

         
         
         return line;
      }


      private Boolean SendMail(string absender, string empfaenger, string betreff, string nachricht, string server, int port, string user, string passwort)
      {

         try
         {

            MailMessage mail = new MailMessage();
            mail.From = new MailAddress(absender);
            mail.To.Add(empfaenger);
            mail.Subject = betreff;
            mail.Body = nachricht;

            SmtpClient mailClient = new SmtpClient(server, port);
            mailClient.EnableSsl = true;

            if (user.Length > 0 && user != string.Empty)
            {
               mailClient.Credentials = new System.Net.NetworkCredential(user, passwort);
            }


            mailClient.Send(mail);
            Console.WriteLine("SUCCESS");
            
            return true;
         }
         catch (Exception e)
         {
            Console.WriteLine("FAILED");
            Console.WriteLine(e.Message);

            TheSecretService.TheST.ZLog(ELF.INFO, "SENDMAIL FAILED = {0}", e.Message);
         }
         
         return false;
      }


      
      public DateTime ParseAsUniversalDateTime(string input)
      {
         try
         {
            input = ReplaceTimeZone(input);
            input = Clean(input);
            input = Regex.Replace(input, @" +", " ");
            input = Regex.Replace(input, @"( +: +)|(: +)|( +:)", ":");
            if (input.Contains(","))
               input = input.Replace(input.Split(',')[0] + ", ", "");
            var parts = input.Replace("\t", string.Empty).Split(' ');
            var year = Convert.ToInt32(parts[2]);
            if (year < 100)
            {
               if (year > 49) year += 1900;
               else year += 2000;
            }
            var month = GetMonth(parts[1]);
            var day = Convert.ToInt32(parts[0]);
            var timeParts = parts[3].Split(':');
            var hour = Convert.ToInt32(timeParts[0]);
            var minute = Convert.ToInt32(timeParts[1]);
            var second = 0;
            if (timeParts.Length > 2)
               second = Convert.ToInt32(timeParts[2]);
            var offsetHours = Convert.ToInt32(parts[4].Substring(0, 3));
            var offsetMinutes = Convert.ToInt32(parts[4].Substring(3, 2));
            var date = new DateTime(year, month, day, hour, minute, second, DateTimeKind.Utc);
            return date.AddHours(-offsetHours).AddMinutes(-offsetMinutes);
         }
         catch (Exception)
         {
            return DateTime.MinValue;
         }
      }

      private string ReplaceTimeZone(string input)
      {
         input = input.Replace("EDT", "-0400");
         input = input.Replace("EST", "-0500");
         input = input.Replace("CDT", "-0500");
         input = input.Replace("CST", "-0600");
         input = input.Replace("MDT", "-0600");
         input = input.Replace("MST", "-0700");
         input = input.Replace("PDT", "-0700");
         input = input.Replace("PST", "-0800");
         input = input.Replace("UT", "+0000");
         input = input.Replace("GMT", "+0000");
         return input;
      }

      private string Clean(string input)
      {
         return Regex.Replace(input, @"(\(((\\\))|[^)])*\))", "").Trim(' ');
      }

      private int GetMonth(string month)
      {
         switch (month)
         {
            case "Jan": return 1;
            case "Feb": return 2;
            case "Mar": return 3;
            case "Apr": return 4;
            case "May": return 5;
            case "Jun": return 6;
            case "Jul": return 7;
            case "Aug": return 8;
            case "Sep": return 9;
            case "Oct": return 10;
            case "Nov": return 11;
            case "Dec": return 12;
            default: return -1;
         }
      }

      public void Stop()
      {
         terminate = true;
         if (!observerThread.Join(10000))
         {
            try
            {
               observerThread.Abort();
            }
            catch
            {
            }
         }
      }
   }
}
