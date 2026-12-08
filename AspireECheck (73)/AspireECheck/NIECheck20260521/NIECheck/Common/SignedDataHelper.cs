using AutoMapper;
using Azure.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NIECheckCommon.Common;
using NIECheckCommon.Models;
using NIECheckCommon.shared;
using NIGateV3._1.Common;
using NIGateV3._1.Identity;
using System;
using System.ComponentModel.Design;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static System.Net.WebRequestMethods;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace NIECheck.Common
{
    public interface ISignedDataHelper
    {
        //public Task<ActionResult<TResponse>> SendSignedPayload0Save1Async<TPayload, TResponse>(
        //     Identity_DbContextOut db,
        //     TPayload payload,
        //     string fullUrlOrRelativePath,
        //     Func<TPayload, SignedDataPayload> toSignedDataPayload,
        //     CancellationToken ct = default)
        //     where TPayload : UnsignedDataPayload0
        //     where TResponse : SignedDataResponseMsg0;


        //public Task<ActionResult<TResponse>> SendSignedPayloadXSave1Async<TPayload, TResponse>(
        //   string fullUrlOrRelativePath,
        //   Identity_DbContextOut db,
        //   TPayload payload,
        //   string? userSignedSignature = null,
        //   string? endrserSignature = null,
        //   CancellationToken ct = default) where TPayload : class
        //   where TResponse : class;

        //public Task<ActionResult<TResponse>> InGoingSendPayloadXXSave1Async<TPayload, TResponse>(
        //   string fullUrlOrRelativePath,
        //   Identity_DbContext db,
        //   TPayload payload,
        //   string? userSignedSignature = null,
        //   string? endrserSignature = null,
        //   CancellationToken ct = default)
        //   where TPayload : class
        //   where TResponse : class;


        //public Task<ActionResult<TResponse>> OutGoingSendPayloadXXSave1Async<TPayload, TResponse>(
        //string fullUrlOrRelativePath,
        //Identity_DbContextOut db,
        //TPayload payload,
        //string? userSignedSignature = null,
        //string? endrserSignature = null,
        //CancellationToken ct = default) 
        //    where TPayload : class
        //   where TResponse : class;



        public Task<ActionResult<TResponse>> SendPayloadXXSave1Async<TPayload, TDB, TResponse>(
           string fullUrlOrRelativePath,
           TDB db,
           TPayload payload,
           string? userSignedSignature = null,
           string? endrserSignature = null,
           CancellationToken ct = default)
           where TDB : DbContext
           where TPayload : class
           where TResponse : class;


        public Task<ActionResult<TResponse>> SendPayloadXXSave1Async<TPayload, TDB, TResponse>(
                  string fullUrlOrRelativePath,
                  TDB db,
                  Request<TPayload> request,
                  string? userSignedSignature = null,
                  string? endrserSignature = null,
                  CancellationToken ct = default)
                  where TDB : DbContext
                  where TPayload : class
                  where TResponse : class;
    }

    public class SignedDataHelper : ISignedDataHelper
    {
        private readonly SignedDataService _signedDataService;
        private readonly SignedDataServiceWithDb _signedDataServiceWithDb;
        private readonly IMapper _mapper;
        private readonly INIDictionaryService _dictionaryService;
        private readonly Identity_DbContext _contextIn;

        public SignedDataHelper(SignedDataService signedDataService, SignedDataServiceWithDb signedDataServiceWithDb, INIDictionaryService dictionaryService, Identity_DbContext context, IMapper mapper)
        {
            _signedDataService = signedDataService ?? throw new ArgumentNullException(nameof(signedDataService));
            _signedDataServiceWithDb = signedDataServiceWithDb ?? throw new ArgumentNullException(nameof(signedDataServiceWithDb));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _dictionaryService = dictionaryService ?? throw new ArgumentNullException(nameof(dictionaryService));
            _contextIn = context ?? throw new ArgumentNullException(nameof(context));
        }


        //public async Task<ActionResult<TResponse>> SendSignedPayload0Save1Async<TPayload, TResponse>(
        // Identity_DbContext db,
        // TPayload payload,
        // //string signature,
        // //string srcBankCode,
        // //string destBankCode,
        // string fullUrlOrRelativePath,
        // //string txType,
        // Func<TPayload, SignedDataPayload> toSignedDataPayload,
        // CancellationToken ct = default)
        // where TPayload : UnsignedDataPayload0
        // where TResponse : SignedDataResponseMsg0
        //{
        //    if (payload == null) return new BadRequestObjectResult("Payload is null.");
        //    if (toSignedDataPayload == null) throw new ArgumentNullException(nameof(toSignedDataPayload));
        //    if (db == null) throw new ArgumentNullException(nameof(db));

        //    var signedDataPayload = toSignedDataPayload(payload);

        //    var res = await _dictionaryService.HGET(/*_contextIn,*/ "BankCredential", "_PayingBank");
        //    BankCredential bankCredential = JsonConvert.DeserializeObject<BankCredential>(res);
        //    var res1 = await _dictionaryService.HGET(/*_contextIn,*/ "ProtectedHeader", "_PayingBank");
        //    NIECheckCommon.Models.ProtectedHeader protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res1);

        //    //UnsignedDataPayload0 userSignedData0 = _mapper.Map<UnsignedDataPayload0>(signedDataPayload.userSignedPayload);
        //    //Request<UnsignedDataPayload0> request = new Request<UnsignedDataPayload0>();

        //    // Correct code:
        //    UnsignedDataPayload0 userSignedData0 = _mapper.Map<UnsignedDataPayload0>(signedDataPayload.userSignedPayload);
        //    Request<UnsignedDataPayload0> request0 = new Request<UnsignedDataPayload0>();
        //    request0.protectedHeader = protectedHeader;
        //    request0.bankCredential = bankCredential;


        //    request0.AddUnsignedData(userSignedData0);
        //    TResponse? response0 = await _signedDataServiceWithDb.PostToUrlAndLogAsync<UnsignedDataPayload0, TResponse>(
        //        db, fullUrlOrRelativePath, request0/*, bankCredential, protectedHeader *//*, ct*/);
        //    return response0;

        //}



        //public async Task<ActionResult<TResponse>> SendSignedPayloadXSave1Async<TPayload, TResponse>(
        //string fullUrlOrRelativePath,
        //Identity_DbContext db,
        //TPayload payload,
        //string? userSignedSignature  = null,
        //string? endrserSignature = null,
        //CancellationToken ct = default)
        //where TPayload : class
        //where TResponse : class
        //{
        //    if (payload == null) return new BadRequestObjectResult("Payload is null.");
        //    if (db == null) throw new ArgumentNullException(nameof(db));
        //    if (string.IsNullOrWhiteSpace(fullUrlOrRelativePath)) return new BadRequestObjectResult("Destination URL or relative path is required.");

        //    // 取得 credentials 與 protected header（可能會拋例外，交由呼叫端或此方法處理）
        //    var res = await _dictionaryService.HGET(/*_contextIn,*/ "BankCredential", "_PayingBank");
        //    if (string.IsNullOrWhiteSpace(res)) return new BadRequestObjectResult("BankCredential not configured.");
        //    BankCredential bankCredential;
        //    try
        //    {
        //        bankCredential = JsonConvert.DeserializeObject<BankCredential>(res)
        //                         ?? throw new InvalidOperationException("BankCredential deserialize returned null.");
        //    }
        //    catch (Exception ex)
        //    {
        //        return new BadRequestObjectResult($"Invalid BankCredential: {ex.Message}");
        //    }

        //    var res1 = await _dictionaryService.HGET(/*_contextIn,*/ "ProtectedHeader", "_PayingBank");
        //    if (string.IsNullOrWhiteSpace(res1)) return new BadRequestObjectResult("ProtectedHeader not configured.");
        //    NIECheckCommon.Models.ProtectedHeader protectedHeader;
        //    try
        //    {
        //        protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res1)
        //                          ?? throw new InvalidOperationException("ProtectedHeader deserialize returned null.");
        //    }
        //    catch (Exception ex)
        //    {
        //        return new BadRequestObjectResult($"Invalid ProtectedHeader: {ex.Message}");
        //    }

        //    // 建立 Request<TPayload>
        //    var request0 = new Request<TPayload>
        //    {
        //        protectedHeader = protectedHeader,
        //        bankCredential = bankCredential
        //    };
        //    request0.AddUnsignedData(payload);
        //    request0.AddUserSignedSignature(userSignedSignature);
        //    request0.AddEndrserSignature(endrserSignature);

        //    TResponse? response0 = await _signedDataServiceWithDb.PostToUrlAndLogAsync<TPayload, TResponse>(
        //        db, fullUrlOrRelativePath, request0/*, bankCredential, protectedHeader *//*, ct*/);
        //    return response0;

        //}

        ///// <summary>
        ///// robust version of SendSignedPayloadXSave1Async with retry and error handling
        ///// </summary>
        ///// <typeparam name="TPayload"></typeparam>
        ///// <typeparam name="TResponse"></typeparam>
        ///// <param name="fullUrlOrRelativePath"></param>
        ///// <param name="db"></param>
        ///// <param name="payload"></param>
        ///// <param name="userSignedSignature"></param>
        ///// <param name="endrserSignature"></param>
        ///// <param name="ct"></param>
        ///// <returns></returns>
        ///// <exception cref="ArgumentNullException"></exception>
        //public async Task<ActionResult<TResponse>> OutGoingSendPayloadXXSave1Async<TPayload, TResponse>(
        //string fullUrlOrRelativePath,
        //Identity_DbContext db,
        //TPayload payload,
        //string? userSignedSignature = null,
        //string? endrserSignature = null,
        //CancellationToken ct = default)
        //where TPayload : class
        //where TResponse : class
        //{
        //    if (payload == null) return new BadRequestObjectResult("Payload is null.");
        //    if (db == null) throw new ArgumentNullException(nameof(db));
        //    if (string.IsNullOrWhiteSpace(fullUrlOrRelativePath)) return new BadRequestObjectResult("Destination URL or relative path is required.");

        //    // 取得 credentials 與 protected header（可能會拋例外，交由呼叫端或此方法處理）
        //    var res = await _dictionaryService.HGET(/*_contextIn,*/ "BankCredential", "_PayingBank");
        //    if (string.IsNullOrWhiteSpace(res)) return new BadRequestObjectResult("BankCredential not configured.");
        //    BankCredential bankCredential;
        //    try
        //    {
        //        bankCredential = JsonConvert.DeserializeObject<BankCredential>(res)
        //                         ?? throw new InvalidOperationException("BankCredential deserialize returned null.");
        //    }
        //    catch (Exception ex)
        //    {
        //        return new BadRequestObjectResult($"Invalid BankCredential: {ex.Message}");
        //    }

        //    var res1 = await _dictionaryService.HGET(/*_contextIn,*/ "ProtectedHeader", "_PayingBank");
        //    if (string.IsNullOrWhiteSpace(res1)) return new BadRequestObjectResult("ProtectedHeader not configured.");
        //    NIECheckCommon.Models.ProtectedHeader protectedHeader;
        //    try
        //    {
        //        protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res1)
        //                          ?? throw new InvalidOperationException("ProtectedHeader deserialize returned null.");
        //    }
        //    catch (Exception ex)
        //    {
        //        return new BadRequestObjectResult($"Invalid ProtectedHeader: {ex.Message}");
        //    }

        //    // 建立 Request<TPayload>
        //    var request0 = new Request<TPayload>
        //    {
        //        protectedHeader = protectedHeader,
        //        bankCredential = bankCredential
        //    };
        //    request0.AddUnsignedData(payload);
        //    if (!string.IsNullOrEmpty(userSignedSignature)) request0.AddUserSignedSignature(userSignedSignature);
        //    if (!string.IsNullOrEmpty(endrserSignature)) request0.AddEndrserSignature(endrserSignature);

        //    // Retry policy (短暫重試)
        //    const int maxAttempts = 3;
        //    int attempt = 0;
        //    Exception? lastEx = null;
        //    TResponse? remoteResponse = null;

        //    while (attempt < maxAttempts && !ct.IsCancellationRequested)
        //    {
        //        attempt++;
        //        try
        //        {
        //            var AccessToken = await _dictionaryService.HGET(/*_contextIn,*/ "NIECheckIP", "Token") ?? string.Empty;
        //            remoteResponse = await _signedDataServiceWithDb
        //                .PostToUrlAndLogAsync<TPayload, TResponse>(db, fullUrlOrRelativePath, request0, AccessToken, ct)
        //                .ConfigureAwait(false);

        //            // 若取得回應（即使為 null，也視為一次成功呼叫），跳出重試循環
        //            break;
        //        }
        //        catch (HttpRequestException httpEx)
        //        {
        //            lastEx = httpEx;
        //            if (attempt >= maxAttempts) break;
        //            await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct).ConfigureAwait(false);
        //            continue;
        //        }
        //        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        //        {
        //            return new BadRequestObjectResult("Operation cancelled.");
        //        }
        //        catch (Exception ex)
        //        {
        //            lastEx = ex;
        //            if (attempt >= maxAttempts) break;
        //            await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct).ConfigureAwait(false);
        //        }
        //    }

        //    // 處理結果：若 remoteResponse 非 null，回傳 Ok(result)
        //    if (remoteResponse != null)
        //    {
        //        return new OkObjectResult(remoteResponse);
        //    }

        //    // remoteResponse 為 null => 建立一個 TResponse 回傳錯誤描述（若能建立）
        //    TResponse? fallback;
        //    try
        //    {
        //        fallback = Activator.CreateInstance<TResponse>();
        //        // 若回應型別有 rCode / rCodeDesc 欄位，設定錯誤
        //        var propRCode = typeof(TResponse).GetProperty("rCode");
        //        var propRCodeDesc = typeof(TResponse).GetProperty("rCodeDesc");
        //        propRCode?.SetValue(fallback, "0131");
        //        propRCodeDesc?.SetValue(fallback, lastEx?.Message ?? "No response from remote service.");
        //    }
        //    catch
        //    {
        //        fallback = null;
        //    }

        //    if (fallback != null)
        //        return new BadRequestObjectResult(fallback);

        //    // 最後回傳通用錯誤
        //    return new BadRequestObjectResult(new { error = lastEx?.Message ?? "No response from remote service." });
        //}


        //public async Task<ActionResult<TResponse>> InGoingSendPayloadXXSave1Async<TPayload, TResponse>(
        //string fullUrlOrRelativePath,
        //Identity_DbContext db,
        //TPayload payload,
        //string? userSignedSignature = null,
        //string? endrserSignature = null,
        //CancellationToken ct = default)
        //where TPayload : class
        //where TResponse : class
        // {
        //     if (payload == null) return new BadRequestObjectResult("Payload is null.");
        //     if (db == null) throw new ArgumentNullException(nameof(db));
        //     if (string.IsNullOrWhiteSpace(fullUrlOrRelativePath)) return new BadRequestObjectResult("Destination URL or relative path is required.");

        //     // 取得 credentials 與 protected header（可能會拋例外，交由呼叫端或此方法處理）
        //     var res = await _dictionaryService.HGET(/*_contextIn,*/ "BankCredential", "_PayingBank");
        //     if (string.IsNullOrWhiteSpace(res)) return new BadRequestObjectResult("BankCredential not configured.");
        //     BankCredential bankCredential;
        //     try
        //     {
        //         bankCredential = JsonConvert.DeserializeObject<BankCredential>(res)
        //                          ?? throw new InvalidOperationException("BankCredential deserialize returned null.");
        //     }
        //     catch (Exception ex)
        //     {
        //         return new BadRequestObjectResult($"Invalid BankCredential: {ex.Message}");
        //     }

        //     var res1 = await _dictionaryService.HGET(/*_contextIn,*/ "ProtectedHeader", "_PayingBank");
        //     if (string.IsNullOrWhiteSpace(res1)) return new BadRequestObjectResult("ProtectedHeader not configured.");
        //     NIECheckCommon.Models.ProtectedHeader protectedHeader;
        //     try
        //     {
        //         protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res1)
        //                           ?? throw new InvalidOperationException("ProtectedHeader deserialize returned null.");
        //     }
        //     catch (Exception ex)
        //     {
        //         return new BadRequestObjectResult($"Invalid ProtectedHeader: {ex.Message}");
        //     }

        //     // 建立 Request<TPayload>
        //     var request0 = new Request<TPayload>
        //     {
        //         protectedHeader = protectedHeader,
        //         bankCredential = bankCredential
        //     };
        //     request0.AddUnsignedData(payload);
        //     if (!string.IsNullOrEmpty(userSignedSignature)) request0.AddUserSignedSignature(userSignedSignature);
        //     if (!string.IsNullOrEmpty(endrserSignature)) request0.AddEndrserSignature(endrserSignature);

        //     // Retry policy (短暫重試)
        //     const int maxAttempts = 3;
        //     int attempt = 0;
        //     Exception? lastEx = null;
        //     TResponse? remoteResponse = null;

        //     while (attempt < maxAttempts && !ct.IsCancellationRequested)
        //     {
        //         attempt++;
        //         try
        //         {
        //             var AccessToken = await _dictionaryService.HGET(/*_contextIn,*/ "NIECheckIP", "Token") ?? string.Empty;
        //             remoteResponse = await _signedDataServiceWithDb
        //                 .PostToUrlAndLogAsync<TPayload, TResponse>(db, fullUrlOrRelativePath, request0, AccessToken, ct)
        //                 .ConfigureAwait(false);

        //             // 若取得回應（即使為 null，也視為一次成功呼叫），跳出重試循環
        //             break;
        //         }
        //         catch (HttpRequestException httpEx)
        //         {
        //             lastEx = httpEx;
        //             if (attempt >= maxAttempts) break;
        //             await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct).ConfigureAwait(false);
        //             continue;
        //         }
        //         catch (OperationCanceledException) when (ct.IsCancellationRequested)
        //         {
        //             return new BadRequestObjectResult("Operation cancelled.");
        //         }
        //         catch (Exception ex)
        //         {
        //             lastEx = ex;
        //             if (attempt >= maxAttempts) break;
        //             await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct).ConfigureAwait(false);
        //         }
        //     }

        //     // 處理結果：若 remoteResponse 非 null，回傳 Ok(result)
        //     if (remoteResponse != null)
        //     {
        //         return new OkObjectResult(remoteResponse);
        //     }

        //     // remoteResponse 為 null => 建立一個 TResponse 回傳錯誤描述（若能建立）
        //     TResponse? fallback;
        //     try
        //     {
        //         fallback = Activator.CreateInstance<TResponse>();
        //         // 若回應型別有 rCode / rCodeDesc 欄位，設定錯誤
        //         var propRCode = typeof(TResponse).GetProperty("rCode");
        //         var propRCodeDesc = typeof(TResponse).GetProperty("rCodeDesc");
        //         propRCode?.SetValue(fallback, "0131");
        //         propRCodeDesc?.SetValue(fallback, lastEx?.Message ?? "No response from remote service.");
        //     }
        //     catch
        //     {
        //         fallback = null;
        //     }

        //     if (fallback != null)
        //         return new BadRequestObjectResult(fallback);

        //     // 最後回傳通用錯誤
        //     return new BadRequestObjectResult(new { error = lastEx?.Message ?? "No response from remote service." });
        // }

        /// <summary>
        /// read bankCredential ProtectedHeader from dictionary
        /// </summary>
        /// <typeparam name="TPayload"></typeparam>
        /// <typeparam name="TDB"></typeparam>
        /// <typeparam name="TResponse"></typeparam>
        /// <param name="fullUrlOrRelativePath"></param>
        /// <param name="db"></param>
        /// <param name="payload"></param>
        /// <param name="userSignedSignature"></param>
        /// <param name="endrserSignature"></param>
        /// <param name="ct"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"></exception>
        //public async Task<ActionResult<TResponse>> SendPayloadXXSave1Async<TPayload,TDB, TResponse>(
        //  string fullUrlOrRelativePath,
        //  TDB db,
        //  TPayload payload,
        //  string? userSignedSignature = null,
        //  string? endrserSignature = null,
        //  CancellationToken ct = default)
        //  where TDB: DbContext
        //  where TPayload : class
        //  where TResponse : class
        //    {
        //        if (payload == null) return new BadRequestObjectResult("Payload is null.");
        //        if (db == null) throw new ArgumentNullException(nameof(db));
        //        if (string.IsNullOrWhiteSpace(fullUrlOrRelativePath)) return new BadRequestObjectResult("Destination URL or relative path is required.");

        //    // 取得 credentials 與 protected header（可能會拋例外，交由呼叫端或此方法處理）
        //        BankCredential bankCredential = null;
        //        var res = await _dictionaryService.HGET(/*_contextIn,*/ "BankCredential", "_ExchangeCenter");
        //        //if (string.IsNullOrWhiteSpace(res)) return new BadRequestObjectResult("BankCredential not configured.");
        //        if (!string.IsNullOrWhiteSpace(res)) 
        //        try
        //        {
        //            bankCredential = JsonConvert.DeserializeObject<BankCredential>(res)
        //                             ?? throw new InvalidOperationException("BankCredential deserialize returned null.");
        //        }
        //        catch (Exception ex)
        //        {
        //            return new BadRequestObjectResult($"Invalid BankCredential: {ex.Message}");
        //        }
        //        var res1 = await _dictionaryService.HGET(/*_contextIn,*/ "ProtectedHeader", "_ExchangeCenter");
        //        //if (string.IsNullOrWhiteSpace(res1)) return new BadRequestObjectResult("ProtectedHeader not configured.");
        //        NIECheckCommon.Models.ProtectedHeader protectedHeader = new();
        //        if (!string.IsNullOrWhiteSpace(res1))
        //        try
        //        {
        //            protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res1)
        //                              ?? throw new InvalidOperationException("ProtectedHeader deserialize returned null.");
        //            protectedHeader.timeStamp = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds(); 
        //        }
        //        catch (Exception ex)
        //        {
        //            return new BadRequestObjectResult($"Invalid ProtectedHeader: {ex.Message}");
        //        }

        //    // 建立 Request<TPayload>
        //        var request0 = new Request<TPayload>();
        //        //{
        //        //    protectedHeader = protectedHeader,
        //        //    bankCredential = bankCredential
        //        //};
        //        request0.AddUnsignedData(payload);
        //        if (!string.IsNullOrEmpty(userSignedSignature)) request0.AddUserSignedSignature(userSignedSignature);
        //        if (!string.IsNullOrEmpty(endrserSignature)) request0.AddEndrserSignature(endrserSignature);

        //        // Retry policy (短暫重試)
        //        const int maxAttempts = 1/*3*/;
        //        int attempt = 0;
        //        Exception? lastEx = null;
        //        TResponse? remoteResponse = null;

        //        while (attempt < maxAttempts && !ct.IsCancellationRequested)
        //        {
        //            attempt++;
        //            try
        //            {

        //            string AccessToken = null;

        //            string code = payload.GetType().GetProperty("destID")?.GetValue(payload).ToString();

        //            if(string.IsNullOrWhiteSpace(code))
        //            {}
        //            else AccessToken = await _dictionaryService.HGET("JWT" + code, "Token") ?? string.Empty;


        //            remoteResponse = await _signedDataServiceWithDb
        //                    .PostToUrlAndLogAsync<TPayload, TResponse>(db, fullUrlOrRelativePath, request0, bankCredential, protectedHeader, AccessToken,ct)
        //                    .ConfigureAwait(false);

        //                // 若取得回應（即使為 null，也視為一次成功呼叫），跳出重試循環
        //                break;
        //            }
        //            catch (HttpRequestException httpEx)
        //            {
        //                lastEx = httpEx;
        //                if (attempt >= maxAttempts) break;
        //                await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct).ConfigureAwait(false);
        //                continue;
        //            }
        //            catch (OperationCanceledException) when (ct.IsCancellationRequested)
        //            {
        //                return new BadRequestObjectResult("Operation cancelled.");
        //            }
        //            catch (Exception ex)
        //            {
        //                lastEx = ex;
        //                if (attempt >= maxAttempts) break;
        //                await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct).ConfigureAwait(false);
        //            }
        //        }

        //        // 處理結果：若 remoteResponse 非 null，回傳 Ok(result)
        //        if (remoteResponse != null)
        //        {
        //            return new OkObjectResult(remoteResponse);
        //        }

        //        // remoteResponse 為 null => 建立一個 TResponse 回傳錯誤描述（若能建立）
        //        TResponse? fallback;
        //        try
        //        {
        //            fallback = Activator.CreateInstance<TResponse>();
        //            // 若回應型別有 rCode / rCodeDesc 欄位，設定錯誤
        //            var propRCode = typeof(TResponse).GetProperty("rCode");
        //            var propRCodeDesc = typeof(TResponse).GetProperty("rCodeDesc");
        //            propRCode?.SetValue(fallback, "0131");
        //            propRCodeDesc?.SetValue(fallback, lastEx?.Message ?? "No response from remote service.");
        //        }
        //        catch
        //        {
        //            fallback = null;
        //        }

        //        if (fallback != null)
        //            return new BadRequestObjectResult(fallback);

        //        // 最後回傳通用錯誤
        //        return new BadRequestObjectResult(new { error = lastEx?.Message ?? "No response from remote service." });
        //    }

        public async Task<ActionResult<TResponse>> SendPayloadXXSave1Async<TPayload, TDB, TResponse>(
        string fullUrlOrRelativePath,
        TDB db,
        TPayload payload,
        string? userSignedSignature = null,
        string? endrserSignature = null,
        CancellationToken ct = default)
        where TDB : DbContext
        where TPayload : class
        where TResponse : class
        {
            if (payload == null) return new BadRequestObjectResult("Payload is null.");
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (string.IsNullOrWhiteSpace(fullUrlOrRelativePath))
                return new BadRequestObjectResult("Destination URL or relative path is required.");

            // ✅ 加入 logging
            var logger = NLog.LogManager.GetCurrentClassLogger();
            logger.Info("SendPayloadXXSave1Async: URL={0}, PayloadType={1}",
                fullUrlOrRelativePath, payload.GetType().Name);

            // 取得 credentials
            BankCredential? bankCredential = null;
            var res = await _dictionaryService.HGET("BankCredential", "_ExchangeCenter");
            if (!string.IsNullOrWhiteSpace(res))
            {
                try
                {
                    bankCredential = JsonConvert.DeserializeObject<BankCredential>(res)
                                     ?? throw new InvalidOperationException("BankCredential deserialize returned null.");
                    logger.Debug("BankCredential loaded successfully");
                }
                catch (Exception ex)
                {
                    logger.Error(ex, "Invalid BankCredential");
                    return new BadRequestObjectResult($"Invalid BankCredential: {ex.Message}");
                }
            }

            // 取得 ProtectedHeader
            NIECheckCommon.Models.ProtectedHeader protectedHeader = new();
            var res1 = await _dictionaryService.HGET("ProtectedHeader", "_ExchangeCenter");
            if (!string.IsNullOrWhiteSpace(res1))
            {
                try
                {
                    protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res1)
                                      ?? throw new InvalidOperationException("ProtectedHeader deserialize returned null.");
                    protectedHeader.timeStamp = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    logger.Debug("ProtectedHeader loaded, timestamp={0}", protectedHeader.timeStamp);
                }
                catch (Exception ex)
                {
                    logger.Error(ex, "Invalid ProtectedHeader");
                    return new BadRequestObjectResult($"Invalid ProtectedHeader: {ex.Message}");
                }
            }

            // 建立 Request
            var request0 = new Request<TPayload>();
            request0.AddUnsignedData(payload);
            if (!string.IsNullOrEmpty(userSignedSignature)) request0.AddUserSignedSignature(userSignedSignature);
            if (!string.IsNullOrEmpty(endrserSignature)) request0.AddEndrserSignature(endrserSignature);

            logger.Info("Request prepared: destID={0}, sourceID={1}", request0.destID, request0.sourceID);

            const int maxAttempts = 1;
            int attempt = 0;
            Exception? lastEx = null;
            TResponse? remoteResponse = null;

            while (attempt < maxAttempts && !ct.IsCancellationRequested)
            {
                attempt++;
                try
                {
                    string? AccessToken = null;
                    string? code = payload.GetType().GetProperty("destID")?.GetValue(payload)?.ToString();

                    if (!string.IsNullOrWhiteSpace(code))
                    {
                        AccessToken = await _dictionaryService.HGET("JWT" + code, "Token") ?? string.Empty;
                        logger.Debug("AccessToken retrieved for code={0}, hasToken={1}", code, !string.IsNullOrEmpty(AccessToken));
                    }

                    logger.Info("Sending request to {0} (attempt {1}/{2})", fullUrlOrRelativePath, attempt, maxAttempts);

                    remoteResponse = await _signedDataServiceWithDb
                        .PostToUrlAndLogAsync<TPayload, TResponse>(db, fullUrlOrRelativePath, request0, bankCredential, protectedHeader, AccessToken, ct);

                    logger.Info("Request succeeded, response type: {0}", remoteResponse?.GetType().Name ?? "null");
                    break;
                }
                catch (HttpRequestException httpEx)
                {
                    lastEx = httpEx;
                    logger.Error(httpEx, "HTTP request failed: StatusCode={0}, Message={1}",
                        httpEx.StatusCode?.ToString() ?? "Unknown", httpEx.Message);

                    if (attempt >= maxAttempts) break;
                    await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    logger.Warn("Operation cancelled");
                    return new BadRequestObjectResult("Operation cancelled.");
                }
                catch (Exception ex)
                {
                    lastEx = ex;
                    logger.Error(ex, "Unexpected exception: {0}", ex.GetType().Name);
                    if (attempt >= maxAttempts) break;
                    await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct);
                }
            }

            if (remoteResponse != null)
            {
                return new OkObjectResult(remoteResponse);
            }

            // 建立 fallback response
            TResponse? fallback;
            try
            {
                fallback = Activator.CreateInstance<TResponse>();
                var propRCode = typeof(TResponse).GetProperty("rCode");
                var propRCodeDesc = typeof(TResponse).GetProperty("rCodeDesc");
                propRCode?.SetValue(fallback, "0131");
                propRCodeDesc?.SetValue(fallback, lastEx?.Message ?? "No response from remote service.");

                logger.Error("Returning error response: {0}", lastEx?.Message ?? "No response");
            }
            catch
            {
                fallback = null;
            }

            if (fallback != null)
                return new BadRequestObjectResult(fallback);

            return new BadRequestObjectResult(new { error = lastEx?.Message ?? "No response from remote service." });
        }

        public async Task<ActionResult<TResponse>> SendPayloadXXSave1Async<TPayload, TDB, TResponse>(
                  string fullUrlOrRelativePath,
                  TDB db,
                  Request<TPayload> request,
                  string? userSignedSignature = null,
                  string? endrserSignature = null,
                  CancellationToken ct = default)
                  where TDB : DbContext
                  where TPayload : class
                  where TResponse : class
        {
            if (request == null) return new BadRequestObjectResult("Payload is null.");
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (string.IsNullOrWhiteSpace(fullUrlOrRelativePath)) return new BadRequestObjectResult("Destination URL or relative path is required.");

            // 取得 credentials 與 protected header（可能會拋例外，交由呼叫端或此方法處理）
            BankCredential bankCredential = null;
            var res = await _dictionaryService.HGET(/*_contextIn,*/ "BankCredential", "_PayingBank");
            if (!string.IsNullOrWhiteSpace(res))
                try
                {
                    bankCredential = JsonConvert.DeserializeObject<BankCredential>(res)
                                     ?? throw new InvalidOperationException("BankCredential deserialize returned null.");
                }
                catch (Exception ex)
                {
                    return new BadRequestObjectResult($"Invalid BankCredential: {ex.Message}");
                }

            var res1 = await _dictionaryService.HGET(/*_context,*/ "ProtectedHeader", "_PayingBank");
            NIECheckCommon.Models.ProtectedHeader protectedHeader = new();
            if (!string.IsNullOrWhiteSpace(res1))
                try
                {
                    protectedHeader = JsonConvert.DeserializeObject<NIECheckCommon.Models.ProtectedHeader>(res1)
                                      ?? throw new InvalidOperationException("ProtectedHeader deserialize returned null.");
                    protectedHeader.timeStamp = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                }
                catch (Exception ex)
                {
                    return new BadRequestObjectResult($"Invalid ProtectedHeader: {ex.Message}");
                }

            // 建立 Request<TPayload>
            var request0 = request;
            if (!string.IsNullOrEmpty(userSignedSignature)) request0.AddUserSignedSignature(userSignedSignature);
            if (!string.IsNullOrEmpty(endrserSignature)) request0.AddEndrserSignature(endrserSignature);
            // Retry policy (短暫重試)
            const int maxAttempts = 1/*3*/;
            int attempt = 0;
            Exception? lastEx = null;
            TResponse? remoteResponse = null;

            while (attempt < maxAttempts && !ct.IsCancellationRequested)
            {
                attempt++;
                try
                {
                    var AccessToken = await _dictionaryService.HGET(/*_context,*/ "NIECheckIP", "Token") ?? string.Empty;
                    remoteResponse = await _signedDataServiceWithDb
                            .PostToUrlAndLogAsync<TPayload, TResponse>(db, fullUrlOrRelativePath, request0,
                            bankCredential, protectedHeader, AccessToken, ct)
                            .ConfigureAwait(false);

                    // 若取得回應（即使為 null，也視為一次成功呼叫），跳出重試循環
                    break;
                }
                catch (HttpRequestException httpEx)
                {
                    lastEx = httpEx;
                    if (attempt >= maxAttempts) break;
                    await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct).ConfigureAwait(false);
                    continue;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    return new BadRequestObjectResult("Operation cancelled.");
                }
                catch (Exception ex)
                {
                    lastEx = ex;
                    if (attempt >= maxAttempts) break;
                    await Task.Delay(TimeSpan.FromMilliseconds(200 * (int)Math.Pow(2, attempt)), ct).ConfigureAwait(false);
                }
            }

            // 處理結果：若 remoteResponse 非 null，回傳 Ok(result)
            if (remoteResponse != null)
            {
                return new OkObjectResult(remoteResponse);
            }

            // remoteResponse 為 null => 建立一個 TResponse 回傳錯誤描述（若能建立）
            TResponse? fallback;
            try
            {
                fallback = Activator.CreateInstance<TResponse>();
                // 若回應型別有 rCode / rCodeDesc 欄位，設定錯誤
                var propRCode = typeof(TResponse).GetProperty("rCode");
                var propRCodeDesc = typeof(TResponse).GetProperty("rCodeDesc");
                propRCode?.SetValue(fallback, "0131");
                propRCodeDesc?.SetValue(fallback, lastEx?.Message ?? "No response from remote service.");
            }
            catch
            {
                fallback = null;
            }

            if (fallback != null)
                return new BadRequestObjectResult(fallback);

            // 最後回傳通用錯誤
            return new BadRequestObjectResult(new { error = lastEx?.Message ?? "No response from remote service." });
        }







        private static string Base64UrlEncode(string input)
        {
            if (input == null) return string.Empty;
            var bytes = Encoding.UTF8.GetBytes(input);
            var base64 = Convert.ToBase64String(bytes);
            // URL-safe: '+' -> '-', '/' -> '_', remove '=' padding
            return base64.TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }



    }


}