using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Elfie.Serialization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NIAdminV1.Identity;

public class Dispatch
{
    private string MonitorID = "";
    private string DB_Config = "";

    private bool keepRunning = true;
    private bool startByHand = false;
    private bool beTerminated = false;
    private bool LDAP4Branch = false;
    private string dispatchDN = "";
    private string dispatchID = "";
    private string XML_String = "";
    private string erd_n_valueDN = "";

    private int intDelay = -1;
    private int XML_Delay = -1;
    private bool AutoRun = true;
    private bool TimeBase = false;
    private string strBegin = "";
    private string strEnding = "";
    private bool EventDriven = false;

    private string strSuffix = "";
    private string strRDN = "";
    private int db_Limit = 100;
    private long db_Delay = 5000;
    private bool SDN = false;

    private /*AppDbContext*/UTFMegaContext _context;

    public Dispatch(/*AppDbContext*/UTFMegaContext context, string DN, string XML_Description, string AttributeDN)
    {
        _context = context;
        dispatchDN = DN;
        erd_n_valueDN = AttributeDN;
        XML_String = XML_Description;
    }

    public async Task Run()
    {
        await DoDispatch();
    }

    public void StopRunning()
    {
        keepRunning = false;
        startByHand = false;
    }

    public void StartManually()
    {
        keepRunning = true;
        startByHand = true;
    }

    public void Terminate()
    {
        StopRunning();
        beTerminated = true;
    }

    public bool IsRunning()
    {
        return keepRunning;
    }

    private async Task DoDispatch()
    {
        try
        {
            if (!AutoRun)
            {
                keepRunning = false;
                while (true)
                {
                    if (!EventDriven && startByHand) await DoDispatch2();
                    if (beTerminated) break;
                    if (intDelay > 0) await Task.Delay(intDelay);
                }
            }
            else
            {
                StartManually();
                while (true)
                {
                    if (!EventDriven && startByHand) await DoDispatch2();
                    if (beTerminated) break;
                    if (intDelay > 0) await Task.Delay(intDelay);
                }
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
        }
    }

    private async Task DoDispatch2()
    {
        try
        {
            var query = _context.ldaps
                .Where(x => x.status/*.Status*/ == "01" && x.vm_dn/*.VmDn*/.Contains($"{strRDN},{strSuffix}"))
                .Take(db_Limit);

            var results = await query.ToListAsync();
            foreach (var record in results)
            {
                await DoDispatch3(record.vm_dn/*.VmDn*/, record.erd_dn/*.ErdDn*/);
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
        }
    }

    //private async Task DoDispatch3(string VirtualDN, string RealDN)
    //{
    //    try
    //    {
    //        var erdRecord = await _context.erds/*.Erd*/.FirstOrDefaultAsync(x => x.erd_dn/*.ErdDn*/ == RealDN);
    //        if (erdRecord != null)
    //        {
    //            Console.WriteLine($"Dispatch [{dispatchID}] : RealDN ==> [{RealDN}]");
    //        }
    //    }
    //    catch (Exception e)
    //    {
    //        Console.WriteLine(e.Message);
    //    }
    //}


    private async Task DoDispatch3(string virtualDN, string realDN)
    {
        try
        {

            var erdRecord = await _context.erds/*.Erd*/.FirstOrDefaultAsync(x => x.erd_dn/*.ErdDn*/ == realDN);
            //        if (erdRecord != null)
            //        {
            //            Console.WriteLine($"Dispatch [{dispatchID}] : RealDN ==> [{RealDN}]");
            //        }
            //if (con == null)
            //    ConnectDB();

            using (SqlCommand cmd = new SqlCommand("SELECT * FROM erd WHERE ERD_DN=@RealDN", con))
            {
                cmd.Parameters.AddWithValue("@RealDN", realDN);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.HasRows)
                    {
                        var records = new List<Dictionary<string, object>>();
                        while (reader.Read())
                        {
                            var row = Enumerable.Range(0, reader.FieldCount)
                                .ToDictionary(i => reader.GetName(i), i => reader[i]);
                            records.Add(row);
                        }

                        foreach (var record in records)
                        {
                            for (int m = 0; m < strQualifier.Count; m++)
                            {
                                bool qualifierMatch = CheckQualifier(record, strQualifier[m]);

                                if (qualifierMatch)
                                {
                                    if (strVerb[m].Equals("MOVE", StringComparison.OrdinalIgnoreCase) && strTarget[m].Length > 0)
                                    {
                                        strTarget[m].ToList().ForEach(target =>
                                        {
                                            string targetDN = virtualDN.Split(',')[0] + "," + target;
                                            using (SqlCommand updateCmd = new SqlCommand("UPDATE ldap SET status='00', vm_dn=@TargetDN WHERE erd_dn=@RealDN AND status='01'", con))
                                            {
                                                updateCmd.Parameters.AddWithValue("@TargetDN", targetDN);
                                                updateCmd.Parameters.AddWithValue("@RealDN", realDN);
                                                int rowsAffected = updateCmd.ExecuteNonQuery();
                                                Console.WriteLine("Update Success: " + (rowsAffected > 0));
                                            }
                                        });
                                    }
                                    break;
                                }
                            }
                        }
                    }
                }
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
        }
    }

    private bool CheckQualifier(Dictionary<string, object> record, string[] qualifier)
    {
        return qualifier.Any(q =>
        {
            var condition = q.Split(new[] { '=', '>', '<', '!' }, 2);
            if (condition.Length < 2) return false;
            string key = condition[0].Trim();
            string value = condition[1].Trim();
            return record.ContainsKey(key) && record[key]?.ToString().Equals(value, StringComparison.OrdinalIgnoreCase) == true;
        });
    }
}

//public class AppDbContext : DbContext
//{
//    public DbSet<Ldap> Ldap { get; set; }
//    public DbSet<Erd> Erd { get; set; }
//}

//public class Ldap
//{
//    public string Status { get; set; }
//    public string VmDn { get; set; }
//    public string ErdDn { get; set; }
//}

//public class Erd
//{
//    public string ErdDn { get; set; }
//}
