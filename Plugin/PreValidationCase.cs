using System;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace BalaPlugins
{
    public class PreValidationCase : IPlugin
    {
        public void Execute(IServiceProvider serviceProvider)
        {
            // 1. Get the Execution Context
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            
            // 2. Get the Organization Service (API)
            IOrganizationServiceFactory factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = factory.CreateOrganizationService(context.UserId);

            // 3. Ensure we are running on a 'Target' entity
            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity targetEntity)
            {
                // Verify this is the "incident" (Case) entity
                if (targetEntity.LogicalName != "incident") return;

                try
                {
                    // 4. Get the Customer ID from the new record
                    if (targetEntity.Contains("customerid"))
                    {
                        EntityReference customerRef = (EntityReference)targetEntity["customerid"];

                        // 5. Query Dataverse: "Count active cases for this customer"
                        QueryExpression query = new QueryExpression("incident");
                        query.ColumnSet = new ColumnSet(false); // We only need the count, not the data
                        query.Criteria.AddCondition("customerid", ConditionOperator.Equal, customerRef.Id);
                        query.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0); // 0 = Active Status

                        EntityCollection results = service.RetrieveMultiple(query);

                        // 6. Validate: If count >= 3, Stop the process
                        if (results.Entities.Count >= 3)
                        {
                            throw new InvalidPluginExecutionException("Validation Failed: This customer already has 3 active cases. Please resolve an existing case before creating a new one.");
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Always catch errors to prevent system crashes
                    throw new InvalidPluginExecutionException("An error occurred in the Max Case Plugin: " + ex.Message);
                }
            }
        }
    }
}