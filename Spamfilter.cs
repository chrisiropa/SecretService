using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Linq;
using System.Configuration;

namespace ss
{
   public class Spamfilter
   {
      
      List<string> absenderBlacklist = new List<string>();
      List<string> betreffBlacklist = new List<string>();
      List<string> whitelist = new List<string>();
      List<string> blacklist = new List<string>();
      
      
      enum section
      {
         none,
         absender,
         betreff,
         whitelist,
         blacklist
      }
            
      private void RefreshLists()
      {
         string blacklistPath = ConfigurationManager.AppSettings["BlacklistFilePath"];
         if (string.IsNullOrWhiteSpace(blacklistPath))
         {
            TheSecretService.TheST.ZLog(ELF.ERROR, "Die Konfiguration 'BlacklistFilePath' fehlt oder ist leer.");
            return;
         }
         
         try
         {
            section section = section.none;
            
            string [] lines = File.ReadAllLines(blacklistPath, Encoding.Default);
            
            foreach(string line in lines)
            {
               switch(section)
               {
                  case section.none:
                     if(line.ToLower().Trim() == "[absender]")
                     {
                        section = section.absender;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[betreff]")
                     {
                        section = section.betreff;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[whitelist]")
                     {
                        section = section.whitelist;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[blacklist]")
                     {
                        section = section.blacklist;
                        continue;
                     } 
                  break;
                  case section.absender:
                     if (line.ToLower().Trim() == "[absender]")
                     {
                        section = section.absender;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[betreff]")
                     {
                        section = section.betreff;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[whitelist]")
                     {
                        section = section.whitelist;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[blacklist]")
                     {
                        section = section.whitelist;
                        continue;
                     } 

                     if (line.Length > 0)
                     {
                        absenderBlacklist.Add(line);
                     }
                  break;
                  case section.betreff:
                     if (line.ToLower().Trim() == "[absender]")
                     {
                        section = section.absender;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[betreff]")
                     {
                        section = section.betreff;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[whitelist]")
                     {
                        section = section.whitelist;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[blacklist]")
                     {
                        section = section.whitelist;
                        continue;
                     } 
                  
                     if(line.Length > 0)
                     {
                        betreffBlacklist.Add(line);
                     }
                  break;
                  case section.whitelist:
                     if (line.ToLower().Trim() == "[absender]")
                     {
                        section = section.absender;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[betreff]")
                     {
                        section = section.betreff;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[whitelist]")
                     {
                        section = section.whitelist;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[blacklist]")
                     {
                        section = section.blacklist;
                        continue;
                     }

                     if (line.Length > 0)
                     {
                        whitelist.Add(line);
                     }
                     break;
                  case section.blacklist:
                     if (line.ToLower().Trim() == "[absender]")
                     {
                        section = section.absender;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[betreff]")
                     {
                        section = section.betreff;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[whitelist]")
                     {
                        section = section.whitelist;
                        continue;
                     }
                     else if (line.ToLower().Trim() == "[blacklist]")
                     {
                        section = section.blacklist;
                        continue;
                     }

                     if (line.Length > 0)
                     {
                        blacklist.Add(line);
                     }
                     break;   
               }
            }
            
            if(betreffBlacklist.Count > 0 && absenderBlacklist.Count > 0)
            {
               TheSecretService.TheST.ZLog(ELF.SUCCESS, "Blacklistdatei erfolgreich gelesen");
            }
            else
            {
               TheSecretService.TheST.ZLog(ELF.ERROR, "Blacklistdatei LEER !");
            }
         }
         catch(Exception e)
         {
            TheSecretService.TheST.ZLog(ELF.ERROR, "Blacklistdatei konnte nicht gelesen werden -> {0} -> {1}", blacklistPath, e.Message);
         }
      }

      public Boolean Whitelist(string mailAdresse)
      {
         foreach (string whiteEMailAdress in whitelist)
         {
            if (mailAdresse.Contains(whiteEMailAdress))
            {
               return true;
            }
         }
         
         return false;
      }
   
   
      public Boolean BetreffzeileOK(string betreff)
      {
         //int spaceCount = betreff.Count(c => c == ' ');
         if(!IsValidString(betreff)) //Mehr als Buchstaben jeweils gefolgt von einem Leerzeichen 
         {
            return false;
         }


         betreff = betreff.ToLower().Replace(".", "").Replace(",", "").Replace("-", "");

         foreach (string badWord in betreffBlacklist)
         {
            if (betreff.Contains(badWord))
            {
               TheSecretService.TheST.ZLog(ELF.WARNING, "ABGEWIESEN WEGEN {0}", badWord);
               return false;
            }
         }

         return true;
      }

      public Boolean AbsenderOK(string absender)
      {
         absender = absender.ToLower();
         
         if(absender.Length == 0)
         {
            TheSecretService.TheST.ZLog(ELF.WARNING, "ABGEWIESEN WEGEN {0} Länge 0", absender);
            return false;
         }
         
         
         foreach(string badWord in absenderBlacklist)
         {
				if(badWord.Contains("halm"))
				{
				}

            if(badWord.Contains("hoka"))
            {
            }


            if(absender.Contains(badWord))
            {
               TheSecretService.TheST.ZLog(ELF.WARNING, "ABGEWIESEN WEGEN {0} (absenderBlacklist)", badWord);
               return false;
            }           
         }

         foreach (string badWord in betreffBlacklist)
         {
            if(badWord.Contains("hoka"))
            {
            }


            if (absender.Contains(badWord))
            {
               TheSecretService.TheST.ZLog(ELF.WARNING, "ABGEWIESEN WEGEN {0} (betreffBlacklist)", badWord);
               return false;
            }
         }
      
         return true;
      }

      
      public Spamfilter()
      {
         RefreshLists();
      }

      public static bool IsValidString(string input)
      {
          int count = 0;
          bool isLetterOrDigit = false;

          foreach (char c in input)
          {
              if (char.IsLetterOrDigit(c))
              {
                  if (isLetterOrDigit) // Vorheriges Zeichen war auch Buchstabe oder Ziffer
                  {
                      return false; // Zwei aufeinanderfolgende Buchstaben oder Ziffern
                  }
                  isLetterOrDigit = true;
              }
              else if (char.IsWhiteSpace(c))
              {
                  if (!isLetterOrDigit) // Vorheriges Zeichen war kein Buchstabe oder Ziffer
                  {
                      return false; // Kein Buchstabe oder Ziffer vor dem Leerzeichen
                  }
                  isLetterOrDigit = false;
                  count++;
              }
              else
              {
                  return false; // Ungültiges Zeichen
              }
          }

          return count >= 7; // Mindestens 7 Paare aus Buchstabe/Ziffer und Leerzeichen
      }

      public Boolean Blacklist(string mailAdresse)
      {
         if(mailAdresse.Contains("ool"))
         {
         }

         foreach (string blackAdresse in blacklist)
         {
				if(blackAdresse.Contains("facebook"))
				{
				}

            if (mailAdresse.Contains(blackAdresse))
            {
               return true;
            }

				if (mailAdresse.ToLower().Contains(blackAdresse.ToLower()))
            {
               return true;
            }
         }

         return false;
      }
   }
}
