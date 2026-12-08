using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using NIECheckCommon.Models;
using System.Net.Http.Json;

namespace BlazorAdminV3.Services;

public class GenericFormService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<GenericFormService> _logger;
    private readonly ProtectedSessionStorage _protectedSessionStore;
    public GenericFormService(HttpClient httpClient, ILogger<GenericFormService> logger, ProtectedSessionStorage protectedSessionStore)
    {
        _httpClient = httpClient;
        _logger = logger;
        _protectedSessionStore = protectedSessionStore; 
    }

    public async Task<List<NIECheckCommon.Models.GenericFormCode>> GetGenericFormsAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("api/GenericFormCodes/GetGenericForms");
            
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<List<NIECheckCommon.Models.GenericFormCode>>() 
                       ?? new List<NIECheckCommon.Models.GenericFormCode>();
            }
            
            _logger.LogWarning("Failed to load forms: {StatusCode}", response.StatusCode);
            return new List<NIECheckCommon.Models.GenericFormCode>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading generic forms");
            throw;
        }
    }

    public async Task<NIECheckCommon.Models.GenericFormCode?> GetGenericFormByIdAsync(long id)
    {
        try
        {
            //return await _httpClient.GetFromJsonAsync<NIECheckCommon.Models.GenericFormCode>($"api/GenericFormCodes/GetGenericForm/{id}");
            var response = await _httpClient.GetAsync("api/GenericFormCodes/GetGenericForms");

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<NIECheckCommon.Models.GenericFormCode>()
                       ?? new NIECheckCommon.Models.GenericFormCode();
            }

            _logger.LogWarning("Failed to load forms: {StatusCode}", response.StatusCode);
            return new NIECheckCommon.Models.GenericFormCode ();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading form {FormId}", id);
            throw;
        }
    }

    public async Task<bool> UpdateGenericFormAsync(long id, NIECheckCommon.Models.GenericFormCode form)
    {
        try
        {
            var response = await _httpClient.PutAsJsonAsync($"api/GenericFormCodes/PutGenericForm/{id}", form);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating form {FormId}", id);
            throw;
        }
    }

    public async Task<bool> DeleteGenericFormAsync(long id)
    {
        try
        {
            var response = await _httpClient.DeleteAsync($"api/GenericFormCodes/DeleteGenericForm/{id}");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting form {FormId}", id);
            throw;
        }
    }

    public async Task<bool> CreateGenericFormAsync(NIECheckCommon.Models.GenericFormCode form)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/GenericFormCodes/PostGenericForm", form);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Form created successfully: {FormCode}", form.FormCode);
                return true;
            }
            
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("Failed to create form: {Error}", error);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating form");
            throw;
        }
    }
}