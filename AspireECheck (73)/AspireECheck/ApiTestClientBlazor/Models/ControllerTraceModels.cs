namespace ApiTestClientBlazor.Models
{
    /// <summary>
    /// Mirrors NIGateV3._1.Identity.Models.NIBankECheckURLParam (NIBankECheck/NIBankECheck/Identity/Models/NIBankECheckURLParam.cs)
    /// - one tag/value pair under a NIBankECheckControllerTrace's Req_ParamList.
    /// </summary>
    public class NIBankECheckURLParam
    {
        public long URLParamId { get; set; }
        public string? tag { get; set; }
        public string? value { get; set; }
    }

    /// <summary>
    /// Mirrors NIGateV3._1.Identity.Models.NIBankECheckControllerTrace (NIBankECheck/NIBankECheck/Identity/Models/
    /// NIBankECheckControllerTrace.cs) - the request-trace row written by the site-wide [Trace] attribute. Field-for-
    /// field copy (same names/types) so System.Text.Json/Newtonsoft round-trips the server's JSON without
    /// any [JsonProperty] remapping; this project doesn't reference NIBankECheck.csproj directly (it's a
    /// separate deployable microservice called over HTTP - see NIBankECheckQueryService), so the type is
    /// duplicated here the same way NIBankECheckModels.cs already mirrors NIBankECheck's own DTOs.
    /// </summary>
    public class NIBankECheckControllerTrace
    {
        public long ControllerTraceId { get; set; }
        public string? ControllerName { get; set; }
        public string? ActionName { get; set; }
        public string? RouteName { get; set; }
        public string? P_Name { get; set; }
        public bool? P_IsAuthenticated { get; set; }
        public string? Index1 { get; set; }
        public string? Index2 { get; set; }
        public List<NIBankECheckURLParam> Req_ParamList { get; set; } = new();

        /// <summary>
        /// Flattened, human-readable rendering of Req_ParamList (e.g. "tag1=val1; tag2=val2"), for use as an
        /// Excel export-only column (GridExcelExportColumn.Field needs a scalar property, not a List).
        /// </summary>
        public string Req_ParamListFlat
        {
            get
            {
                if (Req_ParamList == null || Req_ParamList.Count == 0)
                {
                    return string.Empty;
                }

                var parts = new List<string>();
                foreach (var p in Req_ParamList)
                {
                    parts.Add($"{p.tag}={p.value}");
                }

                return string.Join("; ", parts);
            }
        }
        public string? Req_Path { get; set; }
        public string? Req_Query { get; set; }
        public string? Req_Protocal { get; set; }
        public DateTimeOffset? Req_Timestamp { get; set; }
        public string? Req_LocalIP { get; set; }
        public string? Req_LocalPort { get; set; }
        public string? Req_RemoteIP { get; set; }
        public string? Req_RemotePort { get; set; }
        public string? Req_Method { get; set; }
        public string? Req_Scheme { get; set; }
        public string? Req_ContentType { get; set; }
        public string? Res_Code { get; set; }
        public string? Res_Note { get; set; }
    }

    /// <summary>
    /// Mirrors NIBankECheck.Controllers.ControllerTraceQueryFilter (defined inline in NIBankECheck/
    /// NIBankECheck/Controllers/ControllerTraceController.cs) - the filter body for Query/QueryTags. All
    /// fields optional; an unset (null/blank) field doesn't participate in filtering server-side.
    /// </summary>
    public class ControllerTraceQueryFilter
    {
        public string? ControllerName { get; set; }
        public string? ActionName { get; set; }
        public string? RouteName { get; set; }
        public string? P_Name { get; set; }
        public string? Index1 { get; set; }
        public string? Index2 { get; set; }
        /// <summary>Substring match (Contains) server-side.</summary>
        public string? Req_Path { get; set; }
        public string? Req_Method { get; set; }
        public string? Req_LocalIP { get; set; }
        public string? Req_RemoteIP { get; set; }
        public string? Res_Code { get; set; }
        public DateTimeOffset? ReqTimestampFrom { get; set; }
        public DateTimeOffset? ReqTimestampTo { get; set; }

        /// <summary>Page number, 1-based. Less than 1 is treated as 1 server-side.</summary>
        public int Page { get; set; } = 1;
        /// <summary>Rows per page. Less than 1 is treated as 50 server-side; capped at 500.</summary>
        public int PageSize { get; set; } = 50;
    }

    /// <summary>
    /// Mirrors NIBankECheck.Controllers.ControllerTraceQueryFilterEx (same source file as
    /// ControllerTraceQueryFilter above) - adds the Req_ParamList tag/value match used by QueryEx and
    /// QueryCheckLocalThenFeel. The server-side class duplicates every ControllerTraceQueryFilter field
    /// rather than inheriting from it; this client-side mirror inherits instead purely to avoid repeating
    /// the field list a third time - the JSON it produces is identical either way.
    /// </summary>
    public class ControllerTraceQueryFilterEx : ControllerTraceQueryFilter
    {
        /// <summary>
        /// Each entry filters to rows whose Req_ParamList contains a tag/value pair with a matching tag
        /// and a value starting with the given value (StartsWith) - see ControllerTraceController.QueryEx/
        /// QueryCheckLocalThenFeel. An entry with only tag set (no value) is ignored server-side (the
        /// value-less branch is commented out there); set both tag and value for a given row to take effect.
        /// </summary>
        public List<NIBankECheckURLParam>? Req_ParamList { get; set; }
    }
}
