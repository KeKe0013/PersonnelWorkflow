using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;
using Microsoft.Net.Http.Headers;
using PersonnelWorkflow.Models;
using System.Data;
using System.Numerics;


namespace PersonnelWorkflow.Services
{
    public class FundingService : IFundingService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly dbContext _db;
        public FundingService(dbContext context, IHttpContextAccessor httpContextAccessor)
        {
            _db = context ?? throw new ArgumentNullException(nameof(context));
            _httpContextAccessor = httpContextAccessor;
        }
        public List<SelectListItem> GetPlansByFundingSource(string fundingSource, string usercard)
        {
            usercard = _httpContextAccessor.HttpContext?.Session.GetString("userCard") ?? "";
            List<SelectListItem> plans = new List<SelectListItem>();

            if (fundingSource == "(經常門)計畫預算")
            {
                var parameter = new SqlParameter("@p_UserCard", SqlDbType.VarChar, 12) { Value = usercard };

                using (var command = _db.Database.GetDbConnection().CreateCommand())
                {
                    command.CommandText = "EXEC [dbo].[Pur_spGetProjectBudget] @p_UserCard";
                    command.Parameters.Add(parameter);
                    _db.Database.OpenConnection();

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (reader["sourcetype"]?.ToString() == "1")
                            {
                                var text = reader["projectno"].ToString() + "：" + reader["projectname"].ToString();

                                if (!plans.Any(p => p.Text == text))
                                {
                                    plans.Add(new SelectListItem
                                    {
                                        Value = reader["projectname"].ToString(),
                                        Text = text
                                    });
                                }
                                
                            }
                        }
                    }
                }
            }
            else if (fundingSource == "(經常門)部門預算")
            {
                var parameter = new SqlParameter("@p_UserCard", SqlDbType.VarChar, 12) { Value = usercard };

                using (var command = _db.Database.GetDbConnection().CreateCommand())
                {
                    command.CommandText = "EXEC [dbo].[Pur_spGetDepBudget] @p_UserCard";
                    command.Parameters.Add(parameter);
                    _db.Database.OpenConnection();

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (reader["sourcetype"]?.ToString() == "1")
                            {
                                var text = reader["projectno"].ToString() + "：" + reader["depcname"].ToString();

                                if (!plans.Any(p => p.Text == text))
                                {
                                    plans.Add(new SelectListItem
                                    {
                                        Value = reader["fundname"].ToString(),
                                        Text = text
                                    });
                                }
                            }
                        }
                    }
                }

            }
                return plans;
        }


            public object GetPlanDetail(string planName, string fundingSource, string usercard)
            {
            usercard = _httpContextAccessor.HttpContext?.Session.GetString("userCard") ?? "";
            if (string.IsNullOrEmpty(planName))
                {
                    throw new ArgumentException("Plan name cannot be null or empty.", nameof(planName));
                }

                if (string.IsNullOrEmpty(fundingSource))
                {
                    throw new ArgumentException("Funding source cannot be null or empty.", nameof(fundingSource));
                }

                string storedProcedure;
                if (fundingSource == "(經常門)部門預算")
                {
                    storedProcedure = "EXEC [dbo].[Pur_spGetDepBudget] @p_UserCard";
                }
                else if (fundingSource == "(經常門)計畫預算")
                {
                    storedProcedure = "EXEC [dbo].[Pur_spGetProjectBudget] @p_UserCard";
                }
                else
                {
                    throw new ArgumentException("Invalid funding source.", nameof(fundingSource));
                }

                object planDetail = null;

                var parameter = new SqlParameter("@p_UserCard", SqlDbType.VarChar, 255) { Value = usercard };

                using (var command = _db.Database.GetDbConnection().CreateCommand())
                {
                    command.CommandText = storedProcedure;
                    command.Parameters.Add(parameter);
                    _db.Database.OpenConnection();

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (fundingSource == "(經常門)部門預算")
                            {
                                var depBudget = new DepBudget
                                {
                                    projectno = reader["ProjectNo"]?.ToString(), //會計編號
                                    fundname = reader["FundName"]?.ToString(),   //經費用途說明
                                };

                                if (depBudget.fundname == planName)
                                {
                                    planDetail = depBudget;
                                    break;
                                }
                            }
                            else if (fundingSource == "(經常門)計畫預算")
                            {
                                var projectBudget = new ProjectBudget
                                {
                                    projectno = reader["projectno"]?.ToString(), //會計編號
                                    projno = reader["projno"]?.ToString(),       //計畫編號
                                    comname = reader["comname"]?.ToString(),
                                    startdate = reader["startdate"]?.ToString(),
                                    enddate = reader["enddate"]?.ToString(),
                                    extenddate = reader["extenddate"]?.ToString(),
                                    projectname = reader["projectname"]?.ToString(),    // 計畫名稱
                                    leadername = reader["leadername"]?.ToString(),
                                    pjttype = reader["pjttype"]?.ToString()
                                };

                                if (projectBudget.projectname == planName)
                                {
                                    planDetail = projectBudget;
                                    break;
                                }
                            }
                        }
                    }

                    _db.Database.CloseConnection();
                }

                return planDetail;
            }

            public Studentinfo GetStudentInfo(string studentid)
            {
                var parameter = new SqlParameter("@p_Classno", SqlDbType.VarChar, 12) { Value = studentid };

                var result = _db.Database.ExecuteSqlRaw("EXEC [dbo].[sp_StudentInfo] @p_Classno", parameter);

                using (var command = _db.Database.GetDbConnection().CreateCommand())
                {
                    command.CommandText = "EXEC [dbo].[sp_StudentInfo] @p_Classno";
                    command.Parameters.Add(parameter);
                    _db.Database.OpenConnection();

                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Studentinfo
                            {
                                studentID = reader["Student_ID"].ToString(),
                                cname = reader["Cname"].ToString(),
                                ID = reader["ID"].ToString(),
                                phone = reader["Phone"].ToString(),
                                birthday = reader["Birthday"].ToString(),
                            };
                        }
                    }
                }

                return null;
            }

        public DepHirer GetDepHirerInfo(string usercard)
        {
            usercard = _httpContextAccessor.HttpContext?.Session.GetString("userCard") ?? "";
            var parameter = new SqlParameter("@p_UserCard", SqlDbType.VarChar, 12) { Value = usercard };

            var result = _db.Database.ExecuteSqlRaw("EXEC [dbo].[sp_DepHirer] @p_UserCard", parameter);

            using (var command = _db.Database.GetDbConnection().CreateCommand())
            {
                command.CommandText = "EXEC [dbo].[sp_DepHirer] @p_UserCard";
                command.Parameters.Add(parameter);
                _db.Database.OpenConnection();

                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new DepHirer
                        {
                            UserNo = reader["UserNo"].ToString(),
                            UserName = reader["UserName"].ToString(),
                            Depart = reader["Depart"].ToString(),
                            DepName = reader["DepName"].ToString(),
                            EMail = reader["EMail"].ToString(),
                        };
                    }
                }
            }

            return null;
        }

    }

}
