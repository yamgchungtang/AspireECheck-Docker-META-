//using Microsoft.AspNet.SignalR.Client;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Newtonsoft.Json.Linq;
//using NIAdminV1.Data;
using NIAdminV1.Models;
using NIAdminV1.OutputModels;
using StackExchange.Redis;
using System.Security.Cryptography;
//using YamlDotNet.Core.Tokens;

namespace NIAdminV1.Common
{
    public interface INICacheSynonymClient
    {
        public Task InitializeAsync();

        public Task StartAsync();
        public Task StopAsync();

        //public Task<Result_Model> CallStringSetAsync(string key, object value);

        #region nicache
        #region for string
        public Task<Result_Model> StringSetAsync(string key, object value);
        public Task<object?> StringGetAsync(string key);
        public Task<bool> StringDeleteAsync(string key);
        public Task<string[]?> StringGetAllKeysAsync();
        #endregion for string

        #region for hash
        public Task<bool> HashSetAsync(string key, string field, object value);
        public Task<object?> HashGetAsync(string key, string field);
        public Task<bool> HashDeleteAsync(string key, string field);
        public Task<bool> HashDeleteKeyAsync(string key);
        public Task<List<string>> HashKeysAsync(string key);
        public Task<string[]?> HashGetAllKeysAsync();
        #endregion for hash

        #region for json
        public Task<Result_Model> JsonSetAsync(string key, string jsonString);
        public Task<Result_Model> JsonSetAsync(string key, object jsonObj);
        public Task<string?> JsonGetAsync(string key);
        public Task<Dictionary<string, object>?> JsonGetDictionaryAsync(string key);
        public Task<bool> JsonDeleteAsync(string key);
        #endregion for json

        #region for list
        public Task<long> ListLeftPushAsync(string key, object value);
        public Task<long> ListRightPushAsync(string key, object value);
        public Task<object?> ListRightPopAsync(string key);
        public Task<object?> ListLeftPopAsync(string key);
        public Task<object?> ListRightPopLeftPushAsync(string keySrc, string keyDes);
        public Task<long> ListLengthAsync(string key);
        public Task ListTrimAsync(string key, long start, long stop);
        public Task<long> ListInsertBeforeAsync(string key, object pivote, object value);
        public Task<long> ListInsertAfterAsync(string key, object pivote, object value);
        public Task<long> ListRemoveAsync(string key, object value, long count);
        #endregion for list

        #region for all
        public Task<bool> CompactMM();
        public Task<long> DataLength();
        public Task<long> IndexLength();
        public Task<long> EffectDataSize();
        public Task<bool> ClearAllRecords();

        #endregion for all
        #endregion nicache
    }

    public class NICacheSynonymClient : INICacheSynonymClient
    {
        protected readonly IConfiguration _config;
        protected readonly ILogger<NICacheSynonymClient> _logger;
        protected HubConnection? _connection;
        protected readonly string _niCacheConnection;

        public NICacheSynonymClient(IConfiguration config, ILogger<NICacheSynonymClient> logger)
        {
            _config = config;
            _logger = logger;
            //_niCacheConnection = _config["NICacheConnection"];
            _niCacheConnection = GetCacheConnection();
        }

        protected virtual string GetCacheConnection()
        {
            return _config["NICacheConnection"];
        }
        public async Task InitializeAsync()
        {
            _logger.LogInformation("Initializing SignalR Client...");
            _connection = new HubConnectionBuilder()
                .WithUrl(_niCacheConnection, options =>
                {
                    options.AccessTokenProvider = () => Task.FromResult("your-jwt-token");
                })
                .WithAutomaticReconnect()
                .Build();

            _connection.Closed += async (error) =>
            {
                _logger.LogWarning("Connection closed. Attempting to reconnect...");
                await Task.Delay(1000);
                await StartAsync();
            };

            await StartAsync();
        }

        public async Task StartAsync()
        {
            if (_connection == null)
            {
                throw new InvalidOperationException("Connection has not been initialized. Call InitializeAsync first.");
            }

            try
            {
                await _connection.StartAsync();
                _logger.LogInformation("Successfully connected to the SignalR hub.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while starting the SignalR connection.");
                throw;
            }
        }

        public async Task StopAsync()
        {
            if (_connection != null)
            {
                try
                {
                    await _connection.StopAsync();
                    _logger.LogInformation("Connection stopped successfully.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while stopping the SignalR connection.");
                }
            }
            else
            {
                _logger.LogWarning("No active connection to stop.");
            }
        }

        #region synonyms
        public async Task Initialize(string clientType)
        {
            try
            {
                // Invoke the hub method
                await _connection.InvokeAsync("Initialize", clientType);

                //Console.WriteLine($"Result: {result}");
                return ;
            }
            catch (Exception ex)
            {
               
                return ;
            }
        }

        // GET: api/NISynonyms
        /// <summary>
        /// List all defined synonyms
        /// </summary>
        /// <returns></returns>
        public async Task<IEnumerable<NISynonym>> GetNISynonyms()
        {
            try
            {
                var result = await _connection.InvokeAsync<IEnumerable<NISynonym>>("GetNISynonyms");
                return result;
            }
            catch (Exception ex)
            {
                return new List<NISynonym>();
            }
        }

        // GET: api/NISynonyms/5
        /// <summary>
        /// Get a synonym by id
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>

        public async Task<NISynonym> GetNISynonymByID(long id)
        {
            try
            {
                var result = await _connection.InvokeAsync<NISynonym>("GetNISynonymByID", id);
                return result;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        // PUT: api/NISynonyms/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        /// <summary>
        /// update a synonym by id
        /// </summary>
        /// <param name="id"></param>
        /// <param name="nISynonym"></param>
        /// <returns></returns>

        public async Task<bool> PutNISynonym(long id, NISynonym nISynonym)
        {
            try
            {
                var result = await _connection.InvokeAsync<bool>("PutNISynonym", id, nISynonym);
                return result;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        // POST: api/NISynonyms
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        /// <summary>
        /// Post a new synonym
        /// </summary>
        /// <param name="nISynonym"></param>
        /// <returns></returns>

        public async Task<NISynonym> PostNISynonym(NISynonym nISynonym)
        {
            try
            {
                var result = await _connection.InvokeAsync<NISynonym>("PostNISynonym", nISynonym);
                return result;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        // DELETE: api/NISynonyms/5
        /// <summary>
        /// delete a synonym by id
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        //[HttpDelete("{id}")]
        public async Task<bool> DeleteNISynonym(long id)
        {
            try
            {
                var result = await _connection.InvokeAsync<bool>("DeleteNISynonym", id);
                return result;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        async Task<bool> NISynonymExists(long id)
        {
            try
            {
                var result = await _connection.InvokeAsync<bool>("NISynonymExists", id);
                return result;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
        #endregion synonyms

        #region graph

        public async Task<IEnumerable<NISynonym>> GetNIsynonym()
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<IEnumerable<NISynonym>>("GetNIsynonym");

               
            }
            catch (Exception ex)
            {

                return null;
            }
        }

        public async Task<string> GetNIsynonymGraph()
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<string>("GetNIsynonymGraph");


            }
            catch (Exception ex)
            {

                return null;
            }
        }
       
        public async Task<Result_Model> HSET(string DName1, string DName2)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("HSET",DName1,DName2);


            }
            catch (Exception ex)
            {

                return null;
            }
        }
     
        public async Task<Result_Model> HDEL(string DName1, string DName2)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("HDEL", DName1, DName2);


            }
            catch (Exception ex)
            {

                return null;
            }
        }
       
        public async Task<Result_Model> Clear()
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("Clear");


            }
            catch (Exception ex)
            {

                return null;
            }
        }




      
        public async Task<Result_Model> Append(List<Tuple<string, string>> inData)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("Append", inData);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        
        public async Task<Result_Model> AppendFile(string inDataFilePath)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("AppendFile", inDataFilePath);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
      
        public async Task<List<string>> GetConnected(string inData)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<List<string>>("GetConnected", inData);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        #endregion graph

        //#region smart pool
        ///// <summary>
        ///// Append the jsonObj to an existed one, or create a new one in the cache. If the element existed, it will be updated.
        ///// </summary>
        ///// <param name="caseID"></param>
        ///// <param name="ModelName"></param>
        ///// <param name="jsonObj"></param>
        ///// <returns></returns>
        ///// <remarks>"caseID" and "ModelName" is the identifer of the jsonObject</remarks>

        //public async Task<Result_Model> AddJsonSynonym(string caseID, string ModelName,object jsonObj)
        //{
        //    try
        //    {
        //        // Invoke the hub method
        //        return await _connection.InvokeAsync<Result_Model>("AddJsonSynonym", caseID, ModelName, jsonObj);

        //    }
        //    catch (Exception ex)
        //    {

        //        return null;
        //    }
        //}
        ///// <summary>
        /////  /// Append the jsonObj to an existed one, or create a new one in the cache. If the element existed, it will not be updated.
        ///// </summary>
        ///// <param name="caseID"></param>
        ///// <param name="ModelName"></param>
        ///// <param name="jsonObj"></param>
        ///// <returns></returns>

        //public async Task<Result_Model> AddJsonSynonymNX(string caseID, string ModelName, [FromBody] object jsonObj)
        //{
        //    try
        //    {
        //        // Invoke the hub method
        //        return await _connection.InvokeAsync<Result_Model>("AddJsonSynonymNX", caseID, ModelName, jsonObj);

        //    }
        //    catch (Exception ex)
        //    {

        //        return null;
        //    }
        //}

        ///// <summary>
        ///// Retrieve jsonObject from the cache.
        ///// </summary>
        ///// <param name="caseID"></param>
        ///// <param name="modelName"></param>
        ///// <returns></returns>

        //public async Task<string/*Object*/> GetJsonSynonym(string caseID, string modelName)
        //{
        //    try
        //    {
        //        // Invoke the hub method
        //        return await _connection.InvokeAsync<string>("GetJsonSynonym", caseID, modelName);

        //    }
        //    catch (Exception ex)
        //    {

        //        return null;
        //    }
        //}
        ///// <summary>
        ///// Delete jsonObject from the cache.
        ///// </summary>
        ///// <param name="caseID"></param>
        ///// <param name="modelName"></param>
        ///// <returns></returns>

        //public async Task<Result_Model> DeleteJsonSynonym(string caseID, string modelName)
        //{
        //    try
        //    {
        //        // Invoke the hub method
        //        return await _connection.InvokeAsync<Result_Model>("DeleteJsonSynonym", caseID, modelName);

        //    }
        //    catch (Exception ex)
        //    {

        //        return null;
        //    }
        //}
        ///// <summary>
        ///// Delete all the json obj in cache with the same caseID
        ///// </summary>
        ///// <param name="caseID"></param>
        ///// <returns></returns>

        //public async Task<Result_Model> ClearACase(string caseID)
        //{
        //    try
        //    {
        //        // Invoke the hub method
        //        return await _connection.InvokeAsync<Result_Model>("ClearACase", caseID);

        //    }
        //    catch (Exception ex)
        //    {

        //        return null;
        //    }
        //}
        //#endregion smart pool
        #region json ebag
        //public Task<Result_Model> AddJsonSynonym(string caseID, string ModelName, object jsonObj);
        /// <summary>
        /// Append the jsonObj to an existed one, or create a new one in the cache. If the element existed, it will be updated.
        /// </summary>
        /// <param name="caseID"></param>
        /// <param name="ModelName"></param>
        /// <param name="jsonObj"></param>
        /// <returns></returns>
        /// <remarks>"caseID" and "ModelName" is the identifer of the jsonObject</remarks>

        public async Task<Result_Model> AddJsonSynonym(string caseID, string ModelName, object jsonObj)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("AddJsonSynonym", caseID, ModelName, jsonObj);

            }
            catch (Exception ex)
            {

                return null;
            }
        }


        //public Task<Result_Model> AddJsonSynonymNX(string caseID, string ModelName, object jsonObj);
        /// <summary>
        ///  /// Append the jsonObj to an existed one, or create a new one in the cache. If the element existed, it will not be updated.
        /// </summary>
        /// <param name="caseID"></param>
        /// <param name="ModelName"></param>
        /// <param name="jsonObj"></param>
        /// <returns></returns>

        public async Task<Result_Model> AddJsonSynonymNX(string caseID, string ModelName, object jsonObj)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("AddJsonSynonymNX", caseID, ModelName, jsonObj);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        #region add ebag to cache
        public async Task<Result_Model> AddJsonSynonymEBagMeta(string caseID, byte[] eBag)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("AddJsonSynonymEBagMeta", caseID, eBag);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<Result_Model> AddJsonSynonymEBagMetaNX(string caseID, byte[] eBag)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("AddJsonSynonymEBagMetaNX", caseID, eBag);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<Result_Model> AddJsonSynonymEBagFileMeta(string caseID, string eBagPath)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("AddJsonSynonymEBagFileMeta", caseID, eBagPath);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<Result_Model> AddJsonSynonymEBagMetaFileNX(string caseID, string eBagPath)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("AddJsonSynonymEBagFileMetaNX", caseID, eBagPath);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        #endregion add ebag to cache

        // public Task<string> GetJsonSynonym(string caseID, string modelName);
        /// <summary>
        /// Retrieve jsonObject from the cache.
        /// </summary>
        /// <param name="caseID"></param>
        /// <param name="modelName"></param>
        /// <returns></returns>

        public async Task<string/*Object*/> GetJsonSynonym(string caseID, string modelName)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<string>("GetJsonSynonym", caseID, modelName);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<string> GetYAMLSynonym(string caseID, string modelName)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<string>("AddJsonSynonymNX", caseID, modelName);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<Dictionary<string, object>> GetJsonDictionarySynonym(string caseID, string modelName)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Dictionary<string, object>>("GetJsonDictionarySynonym", caseID, modelName);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task</*Object*/string> GetJsonSynonymForEBag(string caseID, string modelName)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<string>("GetJsonSynonymForEBag", caseID, modelName);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task</*Object*/string> GetYAMLSynonymForEBag(string caseID, string modelName)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<string>("GetYAMLSynonymForEBag", caseID, modelName);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<Dictionary<string, object>> GetJsonDictionarySynonymForEBag(string caseID, string modelName)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Dictionary<string, object>>("GetJsonDictionarySynonymForEBag", caseID, modelName);

            }
            catch (Exception ex)
            {

                return null;
            }
        }

        public async Task<Dictionary<string, object>> UpdateJsonDictionarySynonymForEBag(string caseID, string modelName)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Dictionary<string, object>>("UpdateJsonDictionarySynonymForEBag", caseID, modelName);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<string> UpdateJsonXMLSynonymForEBag(string caseID, string modelName)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<string>("UpdateJsonXMLSynonymForEBag", caseID, modelName);

            }
            catch (Exception ex)
            {

                return null;
            }
        }


        //public Task<Result_Model> ClearACase(string caseID);
        /// <summary>
        /// Delete all the json obj in cache with the same caseID
        /// </summary>
        /// <param name="caseID"></param>
        /// <returns></returns>

        public async Task<Result_Model> ClearACase(string caseID)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("ClearACase", caseID);

            }
            catch (Exception ex)
            {

                return null;
            }
        }


        // public Task<Result_Model> DeleteJsonSynonym(string caseID, string modelName);
        /// <summary>
        /// Delete jsonObject from the cache.
        /// </summary>
        /// <param name="caseID"></param>
        /// <param name="modelName"></param>
        /// <returns></returns>
        public async Task<Result_Model> DeleteJsonSynonym(string caseID, string modelName)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("DeleteJsonSynonym", caseID, modelName);

            }
            catch (Exception ex)
            {

                return null;
            }
        }


        #region ebag creation and editting
        public async Task<Result_Model> CreateANewEBagInCache(string caseID, string modelName)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("CreateANewEBagInCache", caseID, modelName);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<string> CreateNewImageSet(string szRDN, string? szCreatorDN, long nSet, string szRefNodeRDN)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<string>("CreateNewImageSet", szRDN, szCreatorDN, nSet, szRefNodeRDN);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<bool?> SetImageProp(string szRDN, string? szSealSetRDN, string? szSealRDN, string szPropTag, string szPropValue, string? szActorDN = null)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<bool?>("SetImageProp", szRDN, szSealSetRDN,szSealRDN,szPropTag,szPropValue,szActorDN);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<string?> GetImageProp(string szRDN, string? szSealSetRDN, string? szSealRDN, string szPropTag)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<string?>("GetImageProp", szRDN, szSealSetRDN, szSealRDN, szPropTag);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<string> AddNewImage(string szRDN, string szSealSetRDN, string szActorDN, int nType, string szRefNodeRDN, int nTh)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<string>("AddNewImage", szRDN, szSealSetRDN, szActorDN, nType, szRefNodeRDN, nTh);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<bool> Loss(string szRDN, string? szSealSetRDN, string? szSealRDN, bool bLoss, string? OperatorRDN, bool bAntai = false)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<bool>("Loss", szRDN, szSealSetRDN, szSealRDN, bLoss,  OperatorRDN, bAntai);

            }
            catch (Exception ex)
            {

                return false;
            }
        }
        public async Task<string> GetNewImageRDN(string szRDN, string szSealSetRDN, long nTh = -1)
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<string>("GetNewImageRDN", szRDN, szSealSetRDN, nTh);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        #endregion ebag creation
        #region json EBagEditting on cache
        public async Task<int> NumberImageSets(string caseID, string modelName = "meta")
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<int>("NumberImageSets", caseID, modelName);

            }
            catch (Exception ex)
            {

                return -1;
            }
        }
        public async Task<List<string>> AllImageSets(string caseID, string modelName = "meta")
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<List<string>>("AllImageSets", caseID, modelName);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<List<string>> AllImageInASet(string caseID, string modelName = "meta", string rdnSet = "")
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<List<string>>("AllImageInASet", caseID, modelName, rdnSet);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        //public Task<Result_Model> LockImageInASet(string caseID, string modelName = "meta", string rdnSet = "", string lockBy = "admin");
        //public Task<Result_Model> UnlockImageInASet(string caseID, string modelName = "meta", string rdnSet = "", string unlockBy = "admin");
        public async Task<Result_Model> LockAnImageSet(string caseID, string modelName = "meta", string rdnSet = "", string lockBy = "admin")
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("LockAnImageSet", caseID, modelName, rdnSet, lockBy );

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<Result_Model> UnlockAnImageSet(string caseID, string modelName = "meta", string rdnSet = "", string unlockBy = "admin")
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("UnlockAnImageSet", caseID, modelName, rdnSet , unlockBy );

            }
            catch (Exception ex)
            {

                return null;
            }
        }

        public async Task<Result_Model> LockAnImageInASet(string caseID, string modelName = "meta", string rdnSet = "", string rdnImage = "", string lockBy = "admin")
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("LockAnImageInASet", caseID, modelName, rdnSet, rdnImage, lockBy);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<Result_Model> UnlockAnImageInASet(string caseID, string modelName = "meta", string rdnSet = "", string rdnImage = "", string unlockBy = "admin")
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("UnlockAnImageInASet", caseID, modelName , rdnSet, rdnImage, unlockBy);

            }
            catch (Exception ex)
            {

                return null;
            }
        }

        public async Task<Result_Model> LockEntireJsonWithImageSets(string caseID, string lockBy = "admin")
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("LockEntireJsonWithImageSets", caseID, lockBy);

            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<Result_Model> UnlockEntireJsonWithImageSets(string caseID, string unlockBy = "admin")
        {
            try
            {
                // Invoke the hub method
                return await _connection.InvokeAsync<Result_Model>("UnlockEntireJsonWithImageSets", caseID, unlockBy);

            }
            catch (Exception ex)
            {

                return null;
            }
        }

        #endregion json EBagEditting on cache
        #endregion json


        #region nicache
        #region for string

        public async Task<Result_Model> StringSetAsync(string key, object value)
        {
            try
            {
                // Invoke the hub method
                var result = await _connection.InvokeAsync<Result_Model>("StringSetAsync", key, value);

                //Console.WriteLine($"Result: {result}");
                return result;
            }
            catch (Exception ex)
            {
                Result_Model resutl = new Result_Model();
                resutl.errorCode = "1";
                resutl.message = ex.Message;
                return resutl;
            }
        }
        public async Task<object?> StringGetAsync(string key)
        {
            try
            {
                // Invoke the hub method
                var result = await _connection.InvokeAsync<object?>("StringGetAsync", key);

                //Console.WriteLine($"Result: {result}");
                return result;
            }
            catch (Exception ex)
            {

                return null;
            }
        }
        public async Task<bool> StringDeleteAsync(string key)
        {
            try
            {
                // Invoke the hub method
                var result = await _connection.InvokeAsync<bool>("StringDeleteAsync", key);

                //Console.WriteLine($"Result: {result}");
                return result;
            }
            catch (Exception ex)
            {

                return false;
            }
        }
        public async Task<string[]?> StringGetAllKeysAsync()
        {
            try
            {
                // Invoke the hub method
                var result = await _connection.InvokeAsync<string[]?>("StringGetAllKeysAsync");

                //Console.WriteLine($"Result: {result}");
                return result;
            }
            catch (Exception ex)
            {

                return null;
            }
        }
        #endregion for string

        #region for hash
        public async Task<bool> HashSetAsync(string key, string field, object value)
        {
            try
            {
                var result = await _connection.InvokeAsync<bool>("HashSetAsync", key, field, value);
                return result;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
        public async Task<object?> HashGetAsync(string key, string field)
        {
            try
            {
                var result = await _connection.InvokeAsync<object?>("HashGetAsync", key, field);
                return result;
            }
            catch (Exception ex)
            {
                return null;
            }
        }
        public async Task<bool> HashDeleteAsync(string key, string field)
        {
            try
            {
                var result = await _connection.InvokeAsync<bool>("HashDeleteAsync", key, field);
                return result;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
        public async Task<bool> HashDeleteKeyAsync(string key)
        {
            List<string> lstr = await this.HashKeysAsync(key);
            if (lstr != null && lstr.Count > 0)
            {
                foreach (var field in lstr)
                {
                    await HashDeleteAsync(key, field);
                }
                return true;
            }
            return false;
        }
        public async Task<List<string>> HashKeysAsync(string key)
        {
            try
            {
                var result = await _connection.InvokeAsync<List<string>>("HashKeysAsync", key);
                return result;
            }
            catch (Exception ex)
            {
                return null;

            }
        }
        public async Task<string[]?> HashGetAllKeysAsync()
        {
            try
            {
                var result = await _connection.InvokeAsync<string[]?>("HashGetAllKeysAsync");
                return result;
            }
            catch (Exception ex)
            {
                return null;

            }
        }


        #endregion for hash

        #region for json
        public async Task<Result_Model> JsonSetAsync(string key, string jsonString)
        {
            try
            {
                var result = await _connection.InvokeAsync<Result_Model>("JsonSetAsync", key, jsonString);
                return result;
            }
            catch (Exception ex)
            {
                Result_Model resutl = new Result_Model();
                resutl.errorCode = "1";
                resutl.message = ex.Message;
                return resutl;
            }
        }
        public async Task<Result_Model> JsonSetAsync(string key, object jsonObj)
        {
            try
            {
                var result = await _connection.InvokeAsync<Result_Model>("JsonSetObjectAsync", key, jsonObj);
                return result;
            }
            catch (Exception ex)
            {
                Result_Model resutl = new Result_Model();
                resutl.errorCode = "1";
                resutl.message = ex.Message;
                return resutl;
            }
        }
        public async Task<string?> JsonGetAsync(string key)
        {
            try
            {
                var result = await _connection.InvokeAsync<string?>("JsonGetAsync", key);
                return result;
            }
            catch (Exception ex)
            {
                return null;
            }
        }
        public async Task<Dictionary<string, object>?> JsonGetDictionaryAsync(string key)
        {
            try
            {
                var result = await _connection.InvokeAsync<Dictionary<string, object>?>("JsonGetDictionaryAsync", key);
                return result;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        public async Task<bool> JsonDeleteAsync(string key)
        {
            try
            {
                var result = await _connection.InvokeAsync<bool>("JsonDeleteAsync", key);
                return result;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
        #endregion for json

        #region for list
        public async Task<long> ListLeftPushAsync(string key, object value)
        {
            try
            {
                // Invoke the hub method
                var result = await _connection.InvokeAsync<long>("ListLeftPushAsync", key, value);

                //Console.WriteLine($"Result: {result}");
                return result;
            }
            catch (Exception ex)
            {
                return 0;

            }
        }
        public async Task<long> ListRightPushAsync(string key, object value)
        {
            try
            {
                // Invoke the hub method
                var result = await _connection.InvokeAsync<long>("ListRightPushAsync", key, value);

                //Console.WriteLine($"Result: {result}");
                return result;
            }
            catch (Exception ex)
            {
                return 0;

            }
        }
        public async Task<object?> ListLeftPopAsync(string key)
        {
            try
            {
                // Invoke the hub method
                var result = await _connection.InvokeAsync<object?>("ListLeftPopAsync", key);

                //Console.WriteLine($"Result: {result}");
                return result;
            }
            catch (Exception ex)
            {
                return 0;

            }
        }
        public async Task<object?> ListRightPopAsync(string key)
        {
            try
            {
                // Invoke the hub method
                var result = await _connection.InvokeAsync<object?>("ListRightPopAsync", key);

                //Console.WriteLine($"Result: {result}");
                return result;
            }
            catch (Exception ex)
            {
                return 0;

            }
        }
        public async Task<object?> ListRightPopLeftPushAsync(string keySrc, string keyDes)
        {
            try
            {
                // Invoke the hub method
                var result = await _connection.InvokeAsync<object?>("ListRightPopLeftPushAsync", keySrc, keyDes);

                //Console.WriteLine($"Result: {result}");
                return result;
            }
            catch (Exception ex)
            {
                return 0;

            }
        }
        public async Task<long> ListLengthAsync(string key)
        {
            try
            {
                // Invoke the hub method
                var result = await _connection.InvokeAsync<long>("ListLengthAsync", key);

                //Console.WriteLine($"Result: {result}");
                return result;
            }
            catch (Exception ex)
            {
                return 0;

            }
        }
        public async Task ListTrimAsync(string key, long start, long stop)
        {
            try
            {
                // Invoke the hub method
                await _connection.InvokeAsync("ListTrimAsync", key, start, stop);

                //Console.WriteLine($"Result: {result}");
                return;
            }
            catch (Exception ex)
            {
                return;

            }
        }
        public async Task<long> ListInsertBeforeAsync(string key, object pivote, object value)
        {
            try
            {
                // Invoke the hub method
                var result = await _connection.InvokeAsync<long>("ListInsertBeforeAsync", key, pivote, value);

                //Console.WriteLine($"Result: {result}");
                return result;
            }
            catch (Exception ex)
            {
                return 0;

            }
        }
        public async Task<long> ListInsertAfterAsync(string key, object pivote, object value)
        {
            try
            {
                // Invoke the hub method
                var result = await _connection.InvokeAsync<long>("ListInsertAfterAsync", key, pivote, value);

                //Console.WriteLine($"Result: {result}");
                return result;
            }
            catch (Exception ex)
            {
                return 0;

            }
        }
        public async Task<long> ListRemoveAsync(string key, object value, long count)
        {
            try
            {
                // Invoke the hub method
                var result = await _connection.InvokeAsync<long>("ListRemoveAsync", key, value, count);

                //Console.WriteLine($"Result: {result}");
                return result;
            }
            catch (Exception ex)
            {
                return 0;

            }
        }
        #endregion for list

        #region for all
        public async Task<bool> CompactMM()
        {
            try
            {
                var result = await _connection.InvokeAsync<bool>("CompactMM");
                return result;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
        public async Task<long> DataLength()
        {
            try
            {
                var result = await _connection.InvokeAsync<long>("DataLength");
                return result;
            }
            catch (Exception ex)
            {
                return -1;
            }

        }
        public async Task<long> IndexLength()
        {
            try
            {
                var result = await _connection.InvokeAsync<long>("IndexLength");
                return result;
            }
            catch (Exception ex)
            {
                return -1;
            }
        }
        public async Task<long> EffectDataSize()
        {
            try
            {
                var result = await _connection.InvokeAsync<long>("CompactMM");
                return result;
            }
            catch (Exception ex)
            {
                return 0;
            }
        }
        public async Task<bool> ClearAllRecords()
        {
            try
            {
                var result = await _connection.InvokeAsync<bool>("ClearAllRecords");
                return result;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        #endregion for all
        #endregion nicache


    }

    //public class SignalRClientLocal : NICacheSynonymsClient
    //{
    //    public SignalRClientLocal(IConfiguration config, ILogger<NICacheSynonymsClient> logger)
    //        : base(config, logger)
    //    {
    //    }

    //    protected override string GetCacheConnection()
    //    {
    //        return _config["NICacheConnectionLocal"];
    //    }

    //    #region for list
    //    public async Task<long> ListLeftPushAsync(string key, object value)
    //    {
    //        try
    //        {
    //            // Invoke the hub method
    //            var result = await _connection.InvokeAsync<long>("ListLeftPushAsync", key, value);

    //            //Console.WriteLine($"Result: {result}");
    //            return result;
    //        }
    //        catch (Exception ex)
    //        {
    //            return 0;
                
    //        }
    //    }
    //    public async Task<long> ListRightPushAsync(string key, object value)
    //    {
    //        try
    //        {
    //            // Invoke the hub method
    //            var result = await _connection.InvokeAsync<long>("ListRightPushAsync", key, value);

    //            //Console.WriteLine($"Result: {result}");
    //            return result;
    //        }
    //        catch (Exception ex)
    //        {
    //            return 0;

    //        }
    //    }
    //    public async Task<object?> ListLeftPopAsync(string key)
    //    {
    //        try
    //        {
    //            // Invoke the hub method
    //            var result = await _connection.InvokeAsync<object?>("ListLeftPopAsync", key);

    //            //Console.WriteLine($"Result: {result}");
    //            return result;
    //        }
    //        catch (Exception ex)
    //        {
    //            return 0;

    //        }
    //    }
    //    public async Task<object?> ListRightPopAsync(string key)
    //    {
    //        try
    //        {
    //            // Invoke the hub method
    //            var result = await _connection.InvokeAsync<object?>("ListRightPopAsync", key);

    //            //Console.WriteLine($"Result: {result}");
    //            return result;
    //        }
    //        catch (Exception ex)
    //        {
    //            return 0;

    //        }
    //    }
    //    public async Task<object?> ListRightPopLeftPushAsync(string keySrc, string keyDes)
    //    {
    //        try
    //        {
    //            // Invoke the hub method
    //            var result = await _connection.InvokeAsync<object?>("ListRightPopLeftPushAsync", keySrc, keyDes);

    //            //Console.WriteLine($"Result: {result}");
    //            return result;
    //        }
    //        catch (Exception ex)
    //        {
    //            return 0;

    //        }
    //    }
    //    public async Task<long> ListLengthAsync(string key)
    //    {
    //        try
    //        {
    //            // Invoke the hub method
    //            var result = await _connection.InvokeAsync<long>("ListLengthAsync", key);

    //            //Console.WriteLine($"Result: {result}");
    //            return result;
    //        }
    //        catch (Exception ex)
    //        {
    //            return 0;

    //        }
    //    }
    //    public async Task ListTrimAsync(string key, long start, long stop)
    //    {
    //        try
    //        {
    //            // Invoke the hub method
    //           await _connection.InvokeAsync("ListTrimAsync", key, start, stop);

    //            //Console.WriteLine($"Result: {result}");
    //            return ;
    //        }
    //        catch (Exception ex)
    //        {
    //            return ;

    //        }
    //    }
    //    public async Task<long> ListInsertBeforeAsync(string key, object pivote, object value)
    //    {
    //        try
    //        {
    //            // Invoke the hub method
    //            var result = await _connection.InvokeAsync<long>("ListInsertBeforeAsync", key, pivote, value);

    //            //Console.WriteLine($"Result: {result}");
    //            return result;
    //        }
    //        catch (Exception ex)
    //        {
    //            return 0;

    //        }
    //    }
    //    public async Task<long> ListInsertAfterAsync(string key, object pivote, object value)
    //    {
    //        try
    //        {
    //            // Invoke the hub method
    //            var result = await _connection.InvokeAsync<long>("ListInsertAfterAsync", key, pivote, value);

    //            //Console.WriteLine($"Result: {result}");
    //            return result;
    //        }
    //        catch (Exception ex)
    //        {
    //            return 0;

    //        }
    //    }
    //    public async Task<long> ListRemoveAsync(string key, object value, long count)
    //    {
    //        try
    //        {
    //            // Invoke the hub method
    //            var result = await _connection.InvokeAsync<long>("ListRemoveAsync", key, value, count);

    //            //Console.WriteLine($"Result: {result}");
    //            return result;
    //        }
    //        catch (Exception ex)
    //        {
    //            return 0;

    //        }
    //    }
    //    #endregion for list

    //}

    //public class SignalRClientRedis : NICacheSynonymsClient
    //{
    //    public SignalRClientRedis(IConfiguration config, ILogger<NICacheSynonymsClient> logger)
    //        : base(config, logger)
    //    {
    //    }

    //    protected override string GetCacheConnection()
    //    {
    //        return _config["NICacheConnectionRedis"];
    //    }
    //}

   

}
