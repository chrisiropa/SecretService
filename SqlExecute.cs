using System;
using System.Collections.Generic;
using System.Text;
using System.Data;
using System.Data.SqlClient;

namespace SS
{
   public class SqlExecute
   {
      private string stmt;
      private int affectedRows = -1;
      private string connectionString;
      private Dictionary<string, object> parameters = new Dictionary<string,object>();
      
      public int AffectedRows
      {
         get
         {
            return affectedRows;
         }
      }
      
      

      public SqlExecute(string connectionString, string formatString, params object[] paramObjects)
      {
         this.connectionString = connectionString;
         this.stmt = string.Format(formatString, paramObjects);
      }
      
      public void AddParameter(string name, object value)
      {
         parameters[name] = value;
      }
      

      public void Execute()
      {
         SqlConnection sqlConnection = new SqlConnection(this.connectionString);;

         if (sqlConnection == null)
         {
            throw new Exception("SqlExecute.Execute -> Störung der Datenbankverbindung !");
         }

         try
         {
            sqlConnection.Open();
            SqlCommand dataCommand = new SqlCommand();
            dataCommand.Connection = sqlConnection;
            dataCommand.CommandTimeout = 100;
            dataCommand.CommandText = stmt;
            
            foreach(string name in parameters.Keys)
            {
               dataCommand.Parameters.AddWithValue(name, parameters[name]);
            }
            
            affectedRows = dataCommand.ExecuteNonQuery();
            
         }
         catch (Exception e)
         {
            throw new Exception(string.Format("Exception in SqlExecute.Execute -> {0}", e.Message));
         }
         finally
         {
            if(sqlConnection != null)
            {
               if(sqlConnection.State == ConnectionState.Open)
               {
                  sqlConnection.Close();
               }  
            }            
         }
      }
   }
}
