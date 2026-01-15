# 🛡️ Max Case Limit Plugin (Dynamics 365)

A custom **C# Plugin** for Dynamics 365 / Dataverse that enforces strict data quality rules. It prevents a single customer from having too many active support tickets at once.

---

### 📖 For Beginners: What does this actually do?

#### The "Coffee Shop" Analogy
Imagine a busy coffee shop that has a rule: **"One person can only carry 3 coffees at a time."**

If a customer tries to order a 4th coffee:
1.  **Standard System:** The cashier just hands them the 4th coffee, and they drop everything because they can't carry it. The system allows the mess.
2.  **With This Plugin:** Before the cashier accepts the money, a **Security Guard** steps in. The guard counts how many coffees the customer is already holding. If they have 3, the guard says, *"Stop. You must finish or throw away one coffee before you can buy another."*

**In this project:**
* **The Customer** = A Contact in the database.
* **The Coffee** = A Support Case (Ticket).
* **The Security Guard** = **This Plugin Code.**

---

### 🚀 Business Scenario
**The Problem:**
Support agents were getting overwhelmed because some customers would open 10+ tickets simultaneously for the same issue. The manager implemented a policy: *"A customer cannot have more than 3 Active cases."*

**The Challenge:**
Standard Dynamics 365 configuration (Business Rules) only looks at the *screen* you are currently on. It cannot look inside the *database* to count past records.

**The Solution:**
This C# Plugin intercepts the "Save" button. It pauses the transaction, talks to the database API, counts the active records, and rejects the new one if the limit is reached.

---

### ⚙️ How It Works (The Logic Flow)

When a user clicks **"Save"** on a new Case, this code executes the following logic:

1.  **🛑 PAUSE (Pre-Validation):** The system pauses *before* writing to the database. My code wakes up.
2.  **🕵️ IDENTIFY:** The code checks, *"Who is the customer for this new case?"*
3.  **📞 CALL THE API:** The code sends a query to the database:
    > *"Select COUNT of all Cases where Customer = [This ID] AND Status = 'Active'"*
4.  **🧮 DECIDE:**
    * **If Count < 3:** ✅ Allow the save. The process continues normally.
    * **If Count >= 3:** ❌ **BLOCK.** The code throws an error message: *"Validation Failed: Limit exceeded."* The user is stopped, and nothing is saved.

#### Key Code Snippet
This shows how I use the `IOrganizationService` to query the data:
```csharp
QueryExpression query = new QueryExpression("incident");
query.ColumnSet = new ColumnSet(false); // Optimization: Don't retrieve data, just count.
query.Criteria.AddCondition("customerid", ConditionOperator.Equal, customerRef.Id);
query.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0); // 0 = Active

EntityCollection results = service.RetrieveMultiple(query);
```
### 🚀 Installation & Deployment Guide

Since this repository contains the **Source Code**, you must manually compile and register the assembly using the **Plugin Registration Tool (PRT)**.

#### Step 1: Build the Code
1.  Clone this repository.
2.  Open the folder in **VS Code** or **Visual Studio**.
3.  Run the build command in the terminal:
    ```bash
    dotnet build
    ```
4.  Locate the generated DLL file at:
    `Plugin/bin/Debug/net462/Plugin.dll`

#### Step 2: Download Plugin Registration Tool (PRT)
If you don't have the PRT installed, use **PowerShell** to download it from NuGet:
```powershell
nuget install Microsoft.CrmSdk.XrmTooling.PluginRegistrationTool -OutputDirectory C:\Tools
```

*Alternatively, it is often included in the "Power Platform Tools" extension for VS Code.*

#### Step 3: Register the Assembly (The Code)
1.  Open **PluginRegistration.exe**.
2.  Click **Create New Connection**.
    * **Deployment Type:** Office 365
    * **Online Region:** Select your region.
    * **Login:** Enter your Dynamics 365 username/password.
3.  Click **Register** -> **Register New Assembly**.
4.  **Step 1:** Click the "..." button and select the `Plugin.dll` file you built in Step 1.
5.  **Step 2:** Ensure "Select All" is checked.
6.  **Step 3:** Choose **Sandbox** (Isolation Mode) and **Database** (Location).
7.  Click **Register Selected Plugins**.

#### Step 4: Register the Step (The Trigger)
Now we tell Dynamics *when* to run this code.

1.  Find your registered Assembly in the list (e.g., `BalaPlugins`).
2.  Right-click the plugin class (`PreValidationCase`) and select **Register New Step**.
3.  Fill in the form exactly as below:
    * **Message:** `Create`
    * **Primary Entity:** `incident` (This is the "Case" table)
    * **Secondary Entity:** (Leave Blank)
    * **Event Pipeline Stage:** `PreValidation` (Important: Runs before database transaction)
    * **Execution Mode:** `Synchronous`
4.  Click **Register New Step**.

✅ **Done!** Go to your Dynamics 365 environment, try to create 4 active cases for the same customer, and watch the error message appear!

---
*Created by [Bala Gowtham Narisetty]*
