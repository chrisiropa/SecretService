using System;
using System.Collections.Generic;
using System.Security.Policy;
using System.Text;
using System.Text.RegularExpressions;

namespace ss
{
   public class Mail
   {
      private Dictionary<string, string> headerFields = new Dictionary<string,string>();
      private List<string> lines;
      private string text = "";
      private string uID;
      
      private string from = "unknown@gmx.de";

      public string From
      {
         get { return from; }
      }

      public string UId
      {
         get { return uID; }
      }
      
      public Mail(List<string> lines, string uID)
      {
         this.lines = lines;
         this.uID = uID;
         
         Parse();
      }

      private string DecodeBase64(string base64String)
      {
         try
         {
            string test = base64String.Replace("=?UTF-8?b?", "").Replace("?=", "");

            string [] parts = test.Split(new[] { "==" }, StringSplitOptions.None);

            string test1 = parts[0] + "==";

            byte[] bytes = Convert.FromBase64String(test1);
            return Encoding.UTF8.GetString(bytes);
         }
         catch(Exception e)
         {
            try
            {
               string test = base64String.Replace("=?UTF-8?B?", "").Replace("?=", "");

               string [] parts = test.Split(new[] { "==" }, StringSplitOptions.None);

               string test1 = parts[0] + "==";

               byte[] bytes = Convert.FromBase64String(test1);
               return Encoding.UTF8.GetString(bytes);
            }
            catch(Exception e1)
            {
               return "k u n d e n";
            }
         }
      }
      
      public Boolean X5000xDefinitivSpam()
      {
         string betreffZeile = "";
         string absender = "";
         string pattern = "\\s{2,}";
         

         if (headerFields.ContainsKey("Subject"))
         {
            betreffZeile = headerFields["Subject"];
         }

         if (headerFields.ContainsKey("From"))
         {
            absender = headerFields["From"];
            from = absender;
         }

         if(betreffZeile.Contains("=?UTF-8?b?") && (betreffZeile.Contains("==") || betreffZeile.Contains("?=")))
         {
            betreffZeile = DecodeBase64(betreffZeile).Replace('!', ' ').Replace('.', ' ');
         }
         else if(betreffZeile.Contains("=?UTF-8?B?") && (betreffZeile.Contains("==") || betreffZeile.Contains("?=")))
         {
            betreffZeile = DecodeBase64(betreffZeile).Replace('!', ' ').Replace('.', ' ');
         }

         if(absender.Contains("=?UTF-8?b?") && (absender.Contains("==") || absender.Contains("?=")))
         {
            absender = DecodeBase64(absender).Replace('!', ' ').Replace('.', ' ');;
         }
         else if(absender.Contains("=?UTF-8?B?") && (absender.Contains("==") || absender.Contains("?=")))
         {
            absender = DecodeBase64(absender).Replace('!', ' ').Replace('.', ' ');;
         }

         betreffZeile = betreffZeile.Replace((char) 173, ' ');
         betreffZeile = Regex.Replace(betreffZeile, pattern, " ").ToLower();

         absender = absender.Replace((char) 173, ' ');
         absender = Regex.Replace(absender, pattern, " ").ToLower();

         Spamfilter spamfilter = new Spamfilter();
         
         if (spamfilter.Blacklist(absender))
         {
            return true;
         }

         if (spamfilter.Blacklist(betreffZeile))
         {
            return true;
         }

       


         

         

         

         
         
         return false;
      }
      
      public Boolean Spam()
      {
         string betreffZeile = "";
         string absender = "";
         
         if(headerFields.ContainsKey("Subject"))
         {
            betreffZeile = headerFields["Subject"];
         }

         if (headerFields.ContainsKey("From"))
         {
            absender = headerFields["From"];
            from = absender;
         }

         if(absender.Contains("ool"))
         {

         }
         
         Spamfilter spamfilter = new Spamfilter();
         
         if(betreffZeile.Contains("Nutzer-Anfrage zu Ihrer Anzeige"))
         {
            return false;
         }

         if (spamfilter.Whitelist(from))
         {
            //Wenn die Mailadresse auf der Whitelist steht keine weiteren Überprüfungen machen
            //Die Mail soll auf jeden Fall durch !
            return false;
         }
         
         if(!spamfilter.AbsenderOK(absender))
         {
            return true;
         }

         if (!spamfilter.BetreffzeileOK(betreffZeile))
         {
            return true;
         }
      
         return false;
      }

      public void AddText(List<string> responseLines)
      {
         int index = 0;
         foreach(string line in responseLines)
         {
            if(index++ < 1)
            {
               continue;
            }
            if(index > (responseLines.Count - 2))
            {
               break;
            }
            text += line;
            text += Environment.NewLine;
         }
      }

      private void Parse()
      {
         string sKey = "";
         string sValue = "";
         foreach (string sLine in lines)
         {
            if (sLine.Length <= 0 || sLine.StartsWith("*") || sLine == ")")
            {
               continue;
            }
            
            int nPos = sLine.IndexOf(" ");
            if (nPos != -1)
            {
               string sTmpLine = sLine.Substring(0, nPos);
               nPos = sTmpLine.IndexOf(":");
            }
            if (nPos != -1)
            {
               if (sKey.Length > 0)
               {
                  headerFields[sKey] = sValue;
               }
               sKey = sLine.Substring(0, nPos).Trim();
               sValue = sLine.Substring(nPos + 1).Trim();
            }
            else
            {
               sValue += sLine.Trim();
            }
         }
         if (sKey.Length > 0)
         {
            headerFields[sKey] = sValue;
         }
      }

      
   }
}
