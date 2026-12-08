using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace NIECheckCommon.Common
{
    public static class ValidationHelper
    {
        /// <summary>
        /// 驗證模型（不含巢狀物件）
        /// </summary>
        public static (bool IsValid, List<ValidationResult> Errors) ValidateModel<T>(T model)
        {
            if (model == null)
                return (false, new List<ValidationResult> { new ValidationResult("Model cannot be null") });

            var validationResults = new List<ValidationResult>();
            var validationContext = new ValidationContext(model, serviceProvider: null, items: null);

            bool isValid = Validator.TryValidateObject(
                model,
                validationContext,
                validationResults,
                validateAllProperties: true
            );

            return (isValid, validationResults);
        }

        /// <summary>
        /// 遞迴驗證模型及所有巢狀物件
        /// Recursively validate model and all nested objects
        /// </summary>
        public static (bool IsValid, List<ValidationResult> Errors) ValidateModelRecursive<T>(T model)
        {
            var allErrors = new List<ValidationResult>();
            ValidateObjectRecursive(model, "", allErrors, new HashSet<object>());
            return (allErrors.Count == 0, allErrors);
        }

        /// <summary>
        /// 遞迴驗證物件的內部實作
        /// </summary>
        private static void ValidateObjectRecursive(
            object obj,
            string prefix,
            List<ValidationResult> results,
            HashSet<object> visited)
        {
            // 避免 null 和循環參考
            if (obj == null || visited.Contains(obj))
                return;

            // 跳過基本型別和字串
            var type = obj.GetType();
            if (type.IsValueType || type == typeof(string))
                return;

            visited.Add(obj);

            // ✅ 驗證當前物件
            var context = new ValidationContext(obj);
            var errors = new List<ValidationResult>();
            Validator.TryValidateObject(obj, context, errors, validateAllProperties: true);

            // 加上前綴到錯誤訊息
            foreach (var error in errors)
            {
                var memberNames = error.MemberNames.Select(m =>
                    string.IsNullOrEmpty(prefix) ? m : $"{prefix}.{m}");

                results.Add(new ValidationResult(error.ErrorMessage, memberNames));
            }

            // ✅ 遞迴驗證所有屬性
            var properties = type.GetProperties()
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0);

            foreach (var property in properties)
            {
                var value = property.GetValue(obj);
                if (value == null)
                    continue;

                var propertyPrefix = string.IsNullOrEmpty(prefix)
                    ? property.Name
                    : $"{prefix}.{property.Name}";

                // 處理集合
                if (value is IEnumerable enumerable && !(value is string))
                {
                    int index = 0;
                    foreach (var item in enumerable)
                    {
                        if (item != null && !item.GetType().IsValueType && item.GetType() != typeof(string))
                        {
                            ValidateObjectRecursive(item, $"{propertyPrefix}[{index}]", results, visited);
                        }
                        index++;
                    }
                }
                // 處理巢狀物件
                else if (!value.GetType().IsValueType && value.GetType() != typeof(string))
                {
                    ValidateObjectRecursive(value, propertyPrefix, results, visited);
                }
            }
        }

        /// <summary>
        /// 格式化驗證錯誤為易讀字串
        /// </summary>
        public static string FormatErrors(List<ValidationResult> errors)
        {
            if (errors == null || errors.Count == 0)
                return string.Empty;

            return string.Join(Environment.NewLine, errors.Select(e =>
                $"  - {e.ErrorMessage} (欄位: {string.Join(", ", e.MemberNames)})"));
        }

        /// <summary>
        /// 驗證並拋出例外
        /// </summary>
        public static void ValidateAndThrow<T>(T model, bool recursive = true)
        {
            var (isValid, errors) = recursive
                ? ValidateModelRecursive(model)
                : ValidateModel(model);

            if (!isValid)
            {
                throw new ValidationException(
                    $"Validation failed:{Environment.NewLine}{FormatErrors(errors)}");
            }
        }
    }
}