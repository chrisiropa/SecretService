using System;
using System.Collections.Generic;
using System.Text;

namespace ss
{
   public class PrefixBuilder
   {
      private int prefix = 0;
      
      public void Reset()
      {
         prefix = 0;
      }
      
      public string CurrentPrefix
      {
         get
         {
            string tag = prefix.ToString();
            tag = tag.PadLeft(3, '0');
            tag = string.Format("a{0}", tag);
            return tag;
         }
      } 
        
      
      public string NextPrefix
      {
         get
         {
            prefix++;
            
            string tag = prefix.ToString();
            tag = tag.PadLeft(3, '0');
            tag = string.Format("a{0}", tag);
            return tag;
         }
      }
   }
}
