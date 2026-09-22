using UnityEngine;
using System.Collections.Generic;

public class ValidationResult
{
    public string message;
    public bool isValid;
}

public class ValidationReport
{
    public GameObject target;
    public List<ValidationResult> results;
}

public class ValidationConfig
{
    public int expectedLayer;
    public List<System.Type> requiredComponents;
}

public static class ObjectValidator
{
    public static ValidationReport Validate(GameObject target, ValidationConfig config)
    {
        if (target == null)
        {
            return null;
        }

        ValidationReport report = new ValidationReport();

        report.target = target;
        report.results = new List<ValidationResult>();

        ValidationResult scaleResult = new ValidationResult();
        ValidateScale(target, scaleResult);
        report.results.Add(scaleResult);

        ValidationResult layerResult = new ValidationResult();
        ValidateLayer(target, layerResult, config.expectedLayer);
        report.results.Add(layerResult);

        ValidationResult componentsResult = new ValidationResult();
        ValidateComponents(target, config, componentsResult);
        report.results.Add(componentsResult);

        return report;
    }

    public static void ValidateScale(GameObject obj, ValidationResult result)
    {
        if (obj.transform.localScale == Vector3.zero)
        {
            result.message = "Scale is invalid";
            result.isValid = false;
        }
        else
        {
            result.message = "Scale is valid";
            result.isValid = true;
        }
    }

    public static void ValidateLayer(GameObject obj, ValidationResult result, int expectedLayer)
    {
        if(obj.layer == expectedLayer)
        {
            result.message = "Layer is valid";
            result.isValid = true;
        }
        else
        {
            result.message = "Layer is invalid";
            result.isValid = false;
        }
    }

    public static void ValidateComponents(GameObject obj, ValidationConfig config, ValidationResult result)
    {
        result.isValid = true;
        foreach(System.Type type in config.requiredComponents)
        {
            if(obj.GetComponent(type) == null)
            {
                result.message += $"{type.Name} is missing \n";
                result.isValid = false;
            }
            else
            {
                result.message += $"{type.Name} is present \n";
            }
        }
    }
}