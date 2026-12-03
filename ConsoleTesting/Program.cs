// See https://aka.ms/new-console-template for more information

using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Domain.PurchaseRequests.Model;
using Domain.Users;
using MongoDB.Driver;
using SETiAuth.Domain.Shared.Constants;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Ardalis.SmartEnum;
using Infrastructure.Services;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Bibliography;
using Domain;
using Domain.Assets;
using Domain.PurchaseRequests.Dto;
using Domain.PurchaseRequests.Pdf;
using Domain.PurchaseRequests.TypeConstants;
using Domain.Settings;
using Microsoft.AspNetCore.Http;
using MongoDB.Bson;
using MongoDB.Driver.GridFS;
using MongoDB.Driver.Linq;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using QuestPDF.Companion;
using SetiFileStore.Domain.Contracts;
using SetiFileStore.Domain.Contracts.Responses;
using SetiFileStore.FileClient;
using Department = Domain.PurchaseRequests.Model.Department;
using TimeProvider = Infrastructure.Services.TimeProvider;
using PSC.CSharp.Library.CountryData;

//Console.WriteLine($"Address: {HttpClientConstants.LoginApiUrl}");
//await TestMongoIdString();
//await TestMongoQueryIdString();
//await TestSendEmail();
//await CreateVendors();
//await CreateDepartments();
//await TestExcel();
//await PdfWork();
//await TestReadContentJson();

/*var arr2 = "\rMSG"u8.ToArray();
var arr = "\rDOC"u8.ToArray();
foreach (var a in arr) {
    /*Console.WriteLine(a);#1#
    Console.WriteLine ("Hex: {0:X}", a);
}*/

//await TestPdfUpload();

//FileService fileService = new FileService();
//await fileService.DownloadFile("66f5a3b92b11ab38ca3296a1");
//await fileService.DownloadFileStream("66f5ae982b11ab38ca3296a5");
//await fileService.UploadMultipleFiles(["C:\\Users\\aelme\\Documents\\PurchaseRequestData\\PurchaseRequest.pdf","C:\\Users\\aelme\\Documents\\PurchaseRequestData\\PurchaseRequest-2.pdf"]);
//await fileService.UploadFile("C:\\Users\\aelme\\Documents\\PurchaseRequestData\\PurchaseRequest.pdf");

/*Console.WriteLine(TimeProvider.Now());*/

//await TestMessageOrderV2();

//await CreateAvatarFiles();

//await TestPoCollection();
//await TestGeneratePoNumber();
//await DeleteAllPoNumbers();

//await ComplexQueryTest();
//await CheckMongoTime();
//await ModifyPurchaseRequestPo();

/*List<UserActionAlert> alerts = [
    new UserActionAlert() { Okay = false, Item = "Item1" },
    new UserActionAlert() { Okay = false, Item = "Item2" }, 
    new UserActionAlert() { Okay = false, Item = "Item3" },
    new UserActionAlert() { Okay = false, Item = "Item4" },
    new UserActionAlert() { Okay = true, Item = "Item5" }, 
    new UserActionAlert() { Okay = false, Item = "Item6" }
];

Console.WriteLine("Before Sort:");
foreach (var alert in alerts) {
    Console.WriteLine($"{alert.Item}: {alert.Okay}");
}
alerts.Sort();

Console.WriteLine("After Sort:");
foreach (var alert in alerts) {
    Console.WriteLine($"{alert.Item}: {alert.Okay}");
}*/

/*Console.WriteLine("137 80 78 71 13 10 26 10");
Console.WriteLine(string.Join(" ","%PNG"u8.ToArray()));

byte[] pngBytes = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };
byte[] pngBytes2 = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
Console.WriteLine(string.Join(" ", pngBytes));
Console.WriteLine(string.Join(" ", pngBytes2));*/

/*var ext = ".docx";
foreach(var type in FileDisplayType.List) {
    string.Join(",", type.Extensions);
    Console.WriteLine($"Type: {type.Name} Extensions: {string.Join(",", type.Extensions)}");
    if (type.Extensions.Contains(ext)) {
        Console.WriteLine($"Type: {type.Name}");
    }
}*/
/*if (FileDisplayType.DOC.Extensions.Contains(ext)) {
    
} else {
    
}*/
//await DeleteAllPoNumbers();

/*
string? first = "Andrew";
string? last = "Elmendorf";
string init=first?.Substring(0,1) ?? "" + last?.Substring(0,1) ?? "";
Console.WriteLine($"Init: {init}");
Console.WriteLine($"First Sub(0,1): {first.Substring(0,1)}");
Console.WriteLine($"Last Sub(0,1): {last.Substring(0,1)}");
*/

//await FixVendorCountry();

//await CountCheckIn();
//await UpdateAllWithReminders();
//await TestReminder();
//await CleanUpReminderData();
//await MigrateDatabase(false);
//await CreateRemindConfig();
//await UpdateAllWithReminders(true,true);
await UpdateAllWithSilenceReminders(true);
/*var client=new MongoClient("mongodb://172.20.3.41:27017");
var database = client.GetDatabase("purchase_req_db");
var prCollection=database.GetCollection<PurchaseRequest>("purchase_requests_dev");
Builders<PurchaseRequest>.Sort.Descending(e => e.Created);
var first=await prCollection.Find(_ => true).Sort(Builders<PurchaseRequest>.Sort.Descending(e => e.Created)).FirstAsync();
Console.WriteLine($"Created: {first.Created.ToString()}");*/

async Task CreateRemindConfig() {
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var remindCollection = database.GetCollection<RemindConfig>("remind_settings");
    await remindCollection.InsertOneAsync(new RemindConfig() {
        _id = ObjectId.GenerateNewId(),
        ApprovalTimeHrs = 24,
        ApprovalTimeRepeatHrs = 24,
        OrderTimeHrs = 24,
        OrderTimeRepeatHrs = 24,
        CheckInTimeDays = 14,
        CheckInTimeRepeatDays = 7,
    });
    Console.WriteLine("Check Database");
}

async Task CleanUpReminderData() {
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var prCollection=database.GetCollection<BsonDocument>("purchase_requests_dev");
    var filter = Builders<BsonDocument>.Filter.Exists("ReminderDate");
    var items=await prCollection.Find(filter).ToListAsync();
    foreach (var pr in items) {
        Console.WriteLine($"{pr.ToString()}");
    }
}

async Task MigrateDatabase(bool prod=false) {
    //await RemoveAllBadField(prod);
    await UpdateAllWithReminders(prod);
}

async Task RemoveAllBadField(bool prod=false) {
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var prCollection=database.GetCollection<BsonDocument>(prod ? "purchase_requests":"purchase_requests_dev");
    var filter = Builders<BsonDocument>.Filter.Exists("ReminderDate");
    var update = Builders<BsonDocument>.Update.Unset("ReminderDate");
    await prCollection.UpdateManyAsync(filter, update);
    Console.WriteLine("Check database");
}

async Task UpdateAllWithReminders(bool prod=false,bool clearSilence=false) {
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var prCollection=database.GetCollection<PurchaseRequest>(prod ? "purchase_requests":"purchase_requests_dev");
    var update = Builders<PurchaseRequest>.Update
        .Set(e => e.ApprovalRemindDate, DateTime.MinValue)
        .Set(e => e.OrderRemindDate, DateTime.MinValue)
        .Set(e => e.CheckInRemindDate, DateTime.MinValue);
    if (clearSilence) {
        update.Set(e => e.ApproveRemindSilenced, false)
            .Set(e => e.OrderRemindSilenced, false)
            .Set(e => e.CheckInRemindSilenced, false);
    }
    
    await prCollection.UpdateManyAsync(_ => true, update);
    Console.WriteLine("Check Database");
}

async Task UpdateAllWithSilenceReminders(bool prod=false) {
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var prCollection=database.GetCollection<PurchaseRequest>(prod ? "purchase_requests":"purchase_requests_dev");
    var update = Builders<PurchaseRequest>.Update
        .Set(e => e.ApproveRemindSilenced, false)
        .Set(e => e.OrderRemindSilenced, false)
        .Set(e => e.CheckInRemindSilenced, false);
    
    await prCollection.UpdateManyAsync(_ => true, update);
    Console.WriteLine("Check Database");
}

async Task CountCheckIn() {
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var prCollection=database.GetCollection<PurchaseRequest>("purchase_requests");
    var now = TimeProvider.Now();
    
    var filter=Builders<PurchaseRequest>.Filter.Eq(e => e.Status,PrStatus.Ordered);
    var findOptions = new FindOptions<PurchaseRequest>() { BatchSize = 10 };
    using IAsyncCursor<PurchaseRequest>? cursor=await prCollection.FindAsync(filter,findOptions);
    int count=0;
    while (await cursor.MoveNextAsync()) {
        foreach (var item in cursor.Current) {
            
            /*if (_timeProvider.MinutesSince(item.Created)>1) {
                yield return item;
            }*/
            if (TimeProvider.DaysSince(item.OrderedDate) >=14) {
                //yield return item;
                count++;
            }
        }
    }

    Console.WriteLine($"Count: {count}");
}

async Task ChangeApprover(string requester,string oldApprover,string approver) {
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var prCollection=database.GetCollection<PurchaseRequest>("purchase_requests");
    var userCollection=database.GetCollection<UserProfile>("user_profiles");
    var requests=await prCollection.Find(e =>
            e.Approver.Username == oldApprover && e.Requester.Username == requester && e.ApprovalResult == null && e.Receiver==null)
        .ToListAsync();
    var user = await userCollection.Find(e=>e._id==approver).FirstOrDefaultAsync();
    if (user != null) {
        Console.WriteLine($"Requests: {string.Join(',', requests.Select(e => e.Title))}");
        List<WriteModel<PurchaseRequest>> updates=new List<WriteModel<PurchaseRequest>>(requests.Count);
        
        foreach (var request in requests) {
            var filter=Builders<PurchaseRequest>.Filter.And(
                Builders<PurchaseRequest>.Filter.Eq(e => e.Requester.Username, requester),
                Builders<PurchaseRequest>.Filter.Eq(e => e.Approver.Username, oldApprover),
                Builders<PurchaseRequest>.Filter.Eq(e => e.ApprovalResult, null),
                Builders<PurchaseRequest>.Filter.Eq(e => e.Receiver, null),
                Builders<PurchaseRequest>.Filter.Eq(e => e.Title,request.Title));
            var update = Builders<PurchaseRequest>.Update.Set(e => e.Approver, new PrApprover() {
                Email = user.Email,
                Name = $"{user.FirstName} {user.LastName}",
                Username = user._id
            });
            updates.Add(new UpdateOneModel<PurchaseRequest>(filter,update));
        }
        await prCollection.BulkWriteAsync(updates);
        Console.WriteLine("Completed , check database");
    }
}

async Task FixVendorCountry() {
    CountryHelper countryHelper = new CountryHelper();
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var contactCollection = database.GetCollection<Contact>("contacts");
    var countries = countryHelper.GetCountryData();
    var contacts = await contactCollection.OfType<Vendor>().Find(_ => true).ToListAsync();
    
    foreach (var contact in contacts) {
        if ((!string.IsNullOrEmpty(contact.Country)) && contact.Country.Length <= 2) {
            var country = countries?.FirstOrDefault(e => e.CountryShortCode.Contains(contact.Country ?? ""));
            if (country != null) {
                Console.WriteLine($"Contact: {contact.Name} Country: {contact.Country} CountryCode: {country.CountryName}");
                var update = Builders<Contact>.Update
                    .Set(e => e.Country, country.CountryShortCode);
                await contactCollection.UpdateOneAsync(e=>e._id==contact._id,update);
            }else {
                var update=Builders<Contact>.Update.Set(e => e.Country, string.Empty);
                await contactCollection.UpdateOneAsync(e=>e._id==contact._id,update);
            }
        } else if((!string.IsNullOrEmpty(contact.Country)) && contact.Country.Length > 2) {
            var country=countries?.FirstOrDefault(e => e.CountryName.Contains(contact.Country ?? ""));
            if (country != null) {
                Console.WriteLine($"Contact: {contact.Name} Country: {contact.Country} CountryCode: {country.CountryName}");
                var update = Builders<Contact>.Update
                    .Set(e => e.Country, country.CountryShortCode);
                await contactCollection.UpdateOneAsync(e=>e._id==contact._id,update);
            } else {
                var update=Builders<Contact>.Update.Set(e => e.Country, string.Empty);
                await contactCollection.UpdateOneAsync(e=>e._id==contact._id,update);
            }
        } else {
            var update=Builders<Contact>.Update.Set(e => e.Country, string.Empty);
            await contactCollection.UpdateOneAsync(e=>e._id==contact._id,update);
        }
    }
}


async Task GeneratePurchaseRequests() {
    string path = @"C:\Users\aelmendo\Documents\PurchaseRequestData\PurchaseRequestForm.xlsm";
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var contactCollection = database.GetCollection<Contact>("contacts");
    var departmentCollection = database.GetCollection<Department>("departments");
    var collection=database.GetCollection<PurchaseRequest>("purchase_requests");

    List<string> prTitles = [
    "OWR-Heating Pads","SafetyLoop Replacement PSUs","Monitor Stand","ASystem SCSI HDD","Thermocouple Board 2022",
    "Cisco Fiber Replacement","Desk Phones","NAS Replacement Drive","Server Management Software","Screen Beam-ConfC",
    "SDCard Readers And ArduinoMega"];

    foreach (var title in prTitles) {
        PurchaseRequest purchaseRequest = new PurchaseRequest() {
            _id = ObjectId.GenerateNewId(),
            Title = title,
            Description = title,
            Created = TimeProvider.Now(),
            Department = await departmentCollection.Find(e => e.Name == "Support").FirstOrDefaultAsync(),
            Vendor = await contactCollection.OfType<Vendor>().Find(e => e.Name == "Amazon.com").FirstOrDefaultAsync(),
            Status = PrStatus.NeedsApproval,
            Urgent = false,
            PurchaseItems = [
                new PurchaseItem() { ProductName = "Star tech 4 port video splitter/546287str", Quantity = 1, UnitCost = 45.69m },
                new PurchaseItem() { ProductName = "Logitech Mouse/Keyboard Combo/mk432", Quantity = 1, UnitCost = 24.65m },
                new PurchaseItem() { ProductName = "Intel I7 546214 mini pc", Quantity = 3, UnitCost = 459.45m }
            ],
            ShippingType = ShippingTypes.Ground.Value,
            Requester = new PrRequester() {
                Username = "aelmendo",
                Name = "Andrew Elmendorf",
                Email = "aelmendorf@s-et.com"
            },
            Approver = new PrApprover() {
                Name="PR Approve",
                Username = "pr-approver",
                Email = "itsupport@s-et.com"
            },
        };
        purchaseRequest.PurchaseItems.ForEach(e=>e.TotalCost=e.Quantity * e.UnitCost);
        await collection.InsertOneAsync(purchaseRequest);
    }
}

async Task ModifyPurchaseRequestPo() {
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var collection = database.GetCollection<PurchaseRequest>("purchase_requests");
    var purchaseRequests = await collection.Find(e => e.Status== PrStatus.Ordered || e.Status==PrStatus.Delivered).ToListAsync();
    foreach (var purchaseRequest in purchaseRequests) {
        purchaseRequest.PurchaseOrder.ItemType = ItemType.Other.Name;
        purchaseRequest.PurchaseOrder.PurchaseType = PurchaseType.PurchaseCreditType.Name;
        var update=Builders<PurchaseRequest>.Update.Set(e => e.PurchaseOrder, purchaseRequest.PurchaseOrder);
        await collection.UpdateOneAsync(e=>e._id==purchaseRequest._id,update);
        Console.WriteLine($"Updated PurchaseRequest: {purchaseRequest.Title}");
    }
    Console.WriteLine("Completed,Check database");
}

async Task CheckMongoTime() {
    var client = new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var collection = database.GetCollection<PurchaseRequest>("purchase_requests");
    
    using var cursor = await collection.FindAsync(_=>true,new FindOptions<PurchaseRequest>() {
        BatchSize = 10
    });

    while (await cursor.MoveNextAsync())
    {
        var batch = cursor.Current;

        foreach (var item in batch) {
            Console.WriteLine($"MongoTime: {item.Created:h:mm:ss tt zz} " +
                              $" AdjustedTime: {TimeProvider.ToLocal(item.Created):h:mm:ss tt zz}" +
                              $" CurrentTime: {TimeProvider.Now():h:mm:ss tt zz}" +
                              $" DaysSince: {TimeProvider.DaysSince(item.Created)}");
        }
    }
}

async Task ComplexQueryTest() {
    var client = new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var collection = database.GetCollection<Contact>("contacts").OfType<Vendor>();
    
    using var cursor = await collection.FindAsync(_=>true,new FindOptions<Vendor>() {
        BatchSize = 10
    });
    int batchCount = 0;
    while (await cursor.MoveNextAsync())
    {
        var batch = cursor.Current;
        batchCount++;
        foreach (var item in batch) {
           
            Console.WriteLine($"BatchCount: {batchCount} ItemName: {item.Name}");
            Console.WriteLine();
        }
    }
}

async Task DeleteAllPoNumbers() {
    var client = new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var collection = database.GetCollection<PoNumber>("po_numbers");
    await collection.DeleteManyAsync(_ => true);
    PoNumber poNumber = new() {Seq = 0, Initials = "NA",Year = 2024,RequestId = ObjectId.GenerateNewId()};
    poNumber._id = "2024-NA-0000";
    await collection.InsertOneAsync(poNumber);
    Console.WriteLine("Check database");
}

async Task TestGeneratePoNumber() {
    var client = new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var collection = database.GetCollection<PoNumber>("po_numbers");
    var builder = Builders<PoNumber>.Sort;
    var sort = builder.Descending(f => f.Seq);

    var result=await collection.Find(_ => true)
        .Project(e=>e.Seq)
        .Sort(Builders<PoNumber>.Sort.Descending(f=>f.Seq)).Limit(1)
        .FirstOrDefaultAsync();
    
    if (result>0) {
        Console.WriteLine($"PoNumber: {result}");
        PoNumber poNumber = new() { Initials = "AE",Year = 2024 };
        poNumber.Seq = result + 1;
        if(poNumber.Seq/1000>0) {
            poNumber._id=$"{poNumber.Year}-{poNumber.Initials}-{poNumber.Seq}";
        } else {
            if(poNumber.Seq/100>0) {
                poNumber._id=$"{poNumber.Year}-{poNumber.Initials}-0{poNumber.Seq}";

            } else {
                if(poNumber.Seq/10>0) {
                    poNumber._id=$"{poNumber.Year}-{poNumber.Initials}-00{poNumber.Seq}";
                } else {
                    poNumber._id=$"{poNumber.Year}-{poNumber.Initials}-000{poNumber.Seq}";
                }
            }
        }
        Console.WriteLine($"New PoNumber: {poNumber._id}");
        await collection.InsertOneAsync(poNumber);
    } else {
        Console.WriteLine("No PoNumber found");
    }
    
    
}

async Task TestPoCollection() {
    var client = new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var collection = database.GetCollection<PoNumber>("po_numbers");
    //await collection.Indexes.CreateOneAsync(Builders<PoNumber>.IndexKeys.Ascending(e => e.Seq),new CreateIndexOptions() { Unique = true });
    var indexModel= new CreateIndexModel<PoNumber>(Builders<PoNumber>.IndexKeys.Ascending(e => e.Seq),new CreateIndexOptions() { Unique = true });
    await collection.Indexes.CreateOneAsync(indexModel);
    
    /*var filter = Builders<PoNumber>.Filter.Eq(e => e._id, "2024-AE-1621");
    var update = Builders<PoNumber>.Update.Inc(e => e.Seq, 1);
    var options = new FindOneAndUpdateOptions<PoNumber> {
        ReturnDocument = ReturnDocument.After
    };
    var result = await collection.FindOneAndUpdateAsync(filter, update, options);*/

    for (int i = 0; i < 1000; i++) {
         PoNumber poNumber = new() { Seq = i,Initials = "AE",Year = 2024 };
         if(poNumber.Seq/1000>0) {
              poNumber._id=$"{poNumber.Year}-{poNumber.Initials}-{poNumber.Seq}";
         } else {
             if(poNumber.Seq/100>0) {
                 poNumber._id=$"{poNumber.Year}-{poNumber.Initials}-0{poNumber.Seq}";

             } else {
                 if(poNumber.Seq/10>0) {
                     poNumber._id=$"{poNumber.Year}-{poNumber.Initials}-00{poNumber.Seq}";
                 } else {
                     poNumber._id=$"{poNumber.Year}-{poNumber.Initials}-000{poNumber.Seq}";
                 }
             }
         }
         Console.WriteLine($"Inserting: {poNumber._id}");
         await collection.InsertOneAsync(poNumber);
    }
    Console.WriteLine("Check database");
}

void TestNumberFormat() {
    int value = 1;

    for(int i=0;i<4;i++) {
        
        if(value/1000>0) {
            Console.WriteLine($"Value: {value} Modified: {value}");
        } else {
            if(value/100>0) {

                Console.WriteLine($"Value: {value} Modified: 0{value}");
            } else {
                if(value/10>0) {

                    Console.WriteLine($"Value: {value} Modified: 00{value}");
                } else {
                    Console.WriteLine($"Value: {value} Modified: 000{value}");
                }
            }
        }
        value*=10;
    }
}

async Task CreateAvatarFiles() {
    var client = new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("website_shared_db");
    var collection = database.GetCollection<Avatar>("website_avatars");
    string basePath = "C:\\Users\\aelmendo\\RiderProjects\\Purchase-Request-WebApp\\Webapp\\wwwroot\\images\\avatars";
    var avatars = new List<Avatar>();
    var files = Directory.GetFiles(basePath)
        .Select(Path.GetFileName)
        .ToList();
    List<FileData> fileData = [];
    foreach (var file in files) {
        if (!string.IsNullOrEmpty(file)) {
            var tmp = Path.GetFileNameWithoutExtension(file);
            if (!string.IsNullOrEmpty(tmp)) {
                var split = tmp.Split('-');
                Console.WriteLine(file);
                Console.Write($"Count:{split.Length} Array: ");
                for (int i = 0; i < split.Length; i++) {
                    Console.Write($"[{i}]: {split[i]}");
                }

                Console.WriteLine();
                var fileBytes = File.ReadAllBytes(Path.Combine(basePath, file));
                fileData.Add(new FileData(file, fileBytes));
            }
        }
    }

    Console.WriteLine("Upload files, please wait....");
    /*List<string> results = [];*/
    foreach (var data in fileData) {
        var result = await UploadFile(data);
        if (result != null) {
            /*results.Add(result);*/
            await collection.InsertOneAsync(new Avatar() {
                _id = ObjectId.GenerateNewId(),
                Name = data.Name,
                FileId = result,
            });
            Console.WriteLine($"File uploaded. FileId: {result}");
        } else {
            Console.WriteLine("File upload failed");
        }
    }

    /*Console.WriteLine("Files uploaded, creating avatar records....");
    if (results.Count == fileData.Count) {
        for (int i = 0; i < results.Count; i++) {
            avatars.Add(new Avatar() { Name = fileData[i].Name, FileName = results[i] });
        }

        await collection.InsertManyAsync(avatars);
        Console.WriteLine("Avatar database created, check database");
    } else {
        Console.WriteLine("Some files failed to upload, delete the database and try again");
    }*/
}


async Task<string?> UploadFile(FileData data) {
    using var client = new HttpClient();
    client.BaseAddress = new Uri("http://localhost:5065/");
    using var form = new MultipartFormDataContent();
    using var fileContent = new ByteArrayContent(data.Data);
    fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("multipart/form-data");
    form.Add(fileContent, "file",data.Name);
    var domain="avatar";
    if (string.IsNullOrEmpty(domain)) {
        throw new Exception(message: "Missing required configuration: AppDomain. " +
                                     "Please check your appsettings.json file.");
    }
    form.Add(new StringContent(domain), "appDomain");
    //form.Add(new StringContent("purchase_request"), "appDomain");
    HttpResponseMessage response = await client.PostAsync(HttpConstants.FileUploadPath, form);
    Console.WriteLine(response.ToString());
    if (response.IsSuccessStatusCode) {
        var content =await response.Content.ReadFromJsonAsync<FileUploadResponse>();
        return content?.FileId;
    } else {
        return default;
    }
}

async Task<List<string>> UploadMultipleFiles(List<FileData> input) {
    using var client = new HttpClient();
    client.BaseAddress = new Uri("http://localhost:5065/");
    using var form = new MultipartFormDataContent();
    foreach (var fileInput in input) {
        var fileContent = new ByteArrayContent(fileInput.Data);
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("multipart/form-data");
        form.Add(fileContent, "files", fileInput.Name);
    }
    var domain="avatar";
    if (string.IsNullOrEmpty(domain)) {
        throw new Exception(message: "Missing required configuration: AppDomain. " +
                                     "Please check your appsettings.json file.");
    }
    form.Add(new StringContent(domain), "appDomain");
    HttpResponseMessage response = await client.PostAsync(HttpConstants.MultiFileUploadPath, form);
    if (response.IsSuccessStatusCode) {
        var content =await response.Content.ReadFromJsonAsync<MultipleFileUploadResponse>();
        return content?.FileIds ?? new List<string>();
    } else {
        return [];
    }
}

async Task TestMessageOrderV2() {
    var now = DateTime.Now;
    List<ChatMessage> messages = new() {
        new ChatMessage(now, "aelmendo", "Hello"),
        new ChatMessage(now.AddSeconds(5), "aelmendo", "How are you?"),
        new ChatMessage(now.AddSeconds(10), "aelmendo", "I am fine"),
        new ChatMessage(now.AddSeconds(15), "rjain", "What are you doing?"),
        new ChatMessage(now.AddSeconds(20), "rjain", "I am working on a project"),
        new ChatMessage(now.AddSeconds(25), "aelmendo", "What are you doing?"),
        new ChatMessage(now.AddSeconds(30), "rjain", "I am working on a project"),
        new ChatMessage(now.AddSeconds(35), "jdoe", "Hello everyone"),
        new ChatMessage(now.AddSeconds(40), "jdoe", "How's it going?")
    };

    var sortedMessages = messages.OrderBy(m => m.Timestamp).ToList();
    var groupedMessages = new List<List<ChatMessage>>();
    var currentGroup = new List<ChatMessage>();

    for (int i = 0; i < sortedMessages.Count; i++) {
        if (currentGroup.Count == 0 ||
            (sortedMessages[i].Username == currentGroup.Last().Username &&
             sortedMessages[i].Timestamp - currentGroup.Last().Timestamp <= TimeSpan.FromSeconds(20))) {
            currentGroup.Add(sortedMessages[i]);
        } else {
            groupedMessages.Add(new List<ChatMessage>(currentGroup));
            currentGroup.Clear();
            currentGroup.Add(sortedMessages[i]);
        }
    }

    if (currentGroup.Count > 0) {
        groupedMessages.Add(currentGroup);
    }

    foreach (var group in groupedMessages) {
        Console.WriteLine($"Messages from {group.First().Username}:");
        foreach (var message in group) {
            Console.WriteLine($"{message.Timestamp}: {message.Message}");
        }
        Console.WriteLine();
    }
}

async Task TestMessageOrdering() {
    var now=DateTime.Now;
    List<ChatMessage> messages = [
    new ChatMessage(now,"aelmendo","Hello"),
    new ChatMessage(now.AddSeconds(5),"aelmendo","How are you?"),
    new ChatMessage(now.AddSeconds(10),"aelmendo","I am fine"),
    new ChatMessage(now.AddSeconds(15),"rjain","What are you doing?"),
    new ChatMessage(now.AddSeconds(20),"rjain","I am working on a project"),
    new ChatMessage(now.AddSeconds(25),"aelmendo","What are you doing?"),
    new ChatMessage(now.AddSeconds(30),"rjain","I am working on a project")
    ];
    
    var sortedMessages = messages.OrderBy(m => m.Timestamp).ToList();
    var groupedMessages = new List<List<ChatMessage>>();
    var currentGroup = new List<ChatMessage>();

    for (int i = 0; i < sortedMessages.Count; i++) {
        if (currentGroup.Count == 0 || 
            (sortedMessages[i].Username == currentGroup.Last().Username && 
             sortedMessages[i].Timestamp - currentGroup.Last().Timestamp <= TimeSpan.FromMinutes(1))) {
            currentGroup.Add(sortedMessages[i]);
        } else {
            groupedMessages.Add(new List<ChatMessage>(currentGroup));
            currentGroup.Clear();
            currentGroup.Add(sortedMessages[i]);
        }
    }

    if (currentGroup.Count > 0) {
        groupedMessages.Add(currentGroup);
    }

    foreach (var group in groupedMessages) {
        Console.WriteLine($"Messages from {group.First().Username}:");
        foreach (var message in group) {
            Console.WriteLine($"{message.Timestamp}: {message.Message}");
        }
        Console.WriteLine();
    }
}

async Task TestReadContentJson() {
    var jsonString = 
        "[\n  {\n    \"objectId\": \"66f6f924d35e2cf395eadd6f\",\n    \"fileName\": \"PurchaseRequest-2.pdf\",\n    \"isSuccessful\": true,\n    \"errorMessage\": null\n  },\n  {\n    \"objectId\": \"66f6f925d35e2cf395eadd71\",\n    \"fileName\": \"PurchaseRequest - Copy.pdf\",\n    \"isSuccessful\": true,\n    \"errorMessage\": null\n  }\n]";
    var jsonArray=JsonSerializer.Deserialize<JsonArray>(jsonString);
    foreach (var jsonNode in jsonArray) {
        Console.WriteLine(jsonNode["objectId"]);
        Console.WriteLine(jsonNode["fileName"]);
        Console.WriteLine(jsonNode["isSuccessful"]);
        Console.WriteLine(jsonNode["errorMessage"]);
    }
}

/*async Task TestPdfUpload() {
    string url = "http://172.20.4.15:8080/FileStorage/UploadFile";
    string filePath = @"C:\Users\aelme\Documents\PurchaseRequestData\PurchaseRequest-2.pdf";
    using var httpClient = new HttpClient();
    using var form = new MultipartFormDataContent();
    await using var fs = File.OpenRead(filePath);
    using var streamContent = new StreamContent(fs);
    using var fileContent = new ByteArrayContent(await streamContent.ReadAsByteArrayAsync());
    fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("multipart/form-data");
    // "file" parameter name should be the same as the server side input parameter name
    FormFileCollection collection = new FormFileCollection();
    //collection.Add();
    form.Add(fileContent, "file", Path.GetFileName(filePath));
    HttpResponseMessage response = await httpClient.PostAsync(url, form);
}*/


/*async Task UploadFile() {
    var model = await GetPurchaseRequest();
    var document = new PurchaseRequestDocument(model,"C:\\Users\\aelme\\RiderProjects\\Purchase-Request-WebApp\\ConsoleTesting\\seti_logo.png");
    document.GeneratePdf(@"C:\Users\aelme\Documents\PurchaseRequestData\PurchaseRequest.pdf");
    var client = new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var bucket = new GridFSBucket(database, new GridFSBucketOptions() { BucketName = "Nitro" });
    var stream=File.OpenRead(@"C:\Users\aelme\Documents\PurchaseRequestData\PurchaseRequest.pdf");
    MD5.Create();
    var id = await bucket.UploadFromStreamAsync("PurchaseRequest.pdf", stream);
}*/


/*async Task PdfWork() {
    QuestPDF.Settings.License = LicenseType.Community;

    
    var model = await GetPurchaseRequest();
    var document = new PurchaseRequestDocument(model,"C:\\Users\\aelme\\RiderProjects\\Purchase-Request-WebApp\\ConsoleTesting\\seti_logo.png");
    /*var documentMetadata = document.GetMetadata();
    Console.WriteLine($"Width: {documentMetadata.}");#1#
    /*document.GeneratePdf(@"C:\Users\aelme\Documents\PurchaseRequestData\PurchaseRequest.pdf");#1#
    await document.ShowInCompanionAsync();
    
    /*var model = await GetPurchaseOrderDto();
    var document = new PurchaseOrderDocument(model,"C:\\Users\\aelme\\RiderProjects\\Purchase-Request-WebApp\\ConsoleTesting\\seti_logo.png");
    //document.GeneratePdf(@"C:\Users\aelme\Documents\PurchaseRequestData\PurchaseOrder.pdf");
    await document.ShowInCompanionAsync();#1#
}*/

async Task<PurchaseRequest> GetPurchaseRequest() {
    string path = @"C:\Users\aelmendo\Documents\PurchaseRequestData\PurchaseRequestForm.xlsm";
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var collection = database.GetCollection<Contact>("contacts");
    var purchaseRequest=new PurchaseRequest();
    List<PurchaseItem> items = new();
    items.Add(new PurchaseItem() {
        ProductName = "Star tech 4 port video splitter/546287str", Quantity = 1, UnitCost = 45.69m
    });
    items.Add(new PurchaseItem() {
        ProductName = "Logitech Mouse/Keyboard Combo/mk432", Quantity = 1, UnitCost = 24.65m
    });
    items.Add(new PurchaseItem() {
        ProductName = "Intel I7 546214 mini pc", Quantity = 3, UnitCost = 459.45m
    });
    items.ForEach(e=>e.TotalCost=e.Quantity * e.UnitCost);
    purchaseRequest.PurchaseItems = items;
    var vendor = await collection.OfType<Vendor>().Find(e => e.Name == "Amazon.com").FirstOrDefaultAsync();
    if (vendor != null) {
        Console.WriteLine("Vendor Found");
        purchaseRequest.Department = new Department(){Name = "Epi"};
        purchaseRequest.Description = "Consultant Computers";
        purchaseRequest.Vendor = vendor;
        purchaseRequest.ShippingType = ShippingTypes.Ground.Value;
        //purchaseRequest.Requester = "Amanda Elmore";
        purchaseRequest.Urgent = true;
        //purchaseRequest.Approver = "Rakesh Jain";
        purchaseRequest.Title = "Consultant Computers";
        purchaseRequest.Created = DateTime.Now;
        purchaseRequest.AdditionalComments = "The consultant computers are for the HQ consultants. " +
                                            "One computer with windows 11 and a display. Another computer with windows 11 and a display. " +
                                            " Also two keyboards and a mouse for each computers.  " +
                                            "Another filler line to increase the Reason For Purchase. " +
                                            " I want to make sure the wrapping works when writing to a single cell";
        purchaseRequest.Status = PrStatus.NeedsApproval;
        /*purchaseRequest.Approved = false;
        purchaseRequest.Rejected = false;*/
    }
    return purchaseRequest;
}

/*async Task<PurchaseOrderDto> GetPurchaseOrderDto() {
    string path = @"C:\Users\aelmendo\Documents\PurchaseRequestData\PurchaseRequestForm.xlsm";
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var collection = database.GetCollection<Contact>("contacts");
    var purchaseOrder=new PurchaseOrderDto();
    List<PurchaseItem> items = new();
    items.Add(new PurchaseItem() {
        ProductName = "Star tech 4 port video splitter/546287str", Quantity = 1, UnitCost = 45.69m
    });
    items.Add(new PurchaseItem() {
        ProductName = "Logitech Mouse/Keyboard Combo/mk432", Quantity = 1, UnitCost = 24.65m
    });
    items.Add(new PurchaseItem() {
        ProductName = "Intel I7 546214 mini pc", Quantity = 3, UnitCost = 459.45m
    });
    purchaseOrder.Items = items;
    var vendor = await collection.OfType<Vendor>().Find(e => e.Name == "Amazon.com").FirstOrDefaultAsync();
    var contact =await collection.OfType<InternalContact>().Find(e => e.Type==InternalContactType.CompanyMainContact).FirstOrDefaultAsync();
    if (vendor != null) {
        purchaseOrder.Date = DateTime.Now;
        purchaseOrder.PoNumber="2024-AE-1621";
        purchaseOrder.Department = "Support";
        purchaseOrder.Description = "Consultant Computers";
        purchaseOrder.Vendor = vendor;
        purchaseOrder.ShippingMethod = ShippingTypes.Ground.Value;
        purchaseOrder.PaymentTerms = PaymentTerm.NetTerms.Value;
        purchaseOrder.Requester = "Amanda Elmore";
        purchaseOrder.ShipTo = "SETi";
        purchaseOrder.FOB = "Destination";
        purchaseOrder.TotalCost = items.Sum(e => e.Quantity * e.UnitCost);
    }

    if (contact != null) {
        purchaseOrder.ToAddress = contact;
    }
    return purchaseOrder;
}*/

/*async Task TestExcel() {
    string path = @"C:\Users\aelmendo\Documents\PurchaseRequestData\PurchaseRequestForm.xlsm";
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var collection = database.GetCollection<Vendor>("vendors");
    var wb=new XLWorkbook(path);
    var prSheet= wb.Worksheet("Po Req.");

    var vendor = await collection.Find(e => e.Name == "Amazon.com").FirstOrDefaultAsync();
    if (vendor != null) {
        prSheet.Cell(ExcelMap.RequestDate.Value).Value = DateTime.Now.ToString("MM/dd/yyyy");
        prSheet.Cell(ExcelMap.Requester.Value).Value = "Amanda Elmore";
        prSheet.Cell(ExcelMap.Department.Value).Value = "Support";
        prSheet.Cell(ExcelMap.VendorName.Value).Value = vendor.Name;
        prSheet.Cell(ExcelMap.Contact.Value).Value = vendor.Contact;
        prSheet.Cell(ExcelMap.StreetAddress.Value).Value = vendor.StreetAddress;
        prSheet.Cell(ExcelMap.CityStateZip.Value).Value = vendor.CityStateZip;
        prSheet.Cell(ExcelMap.Phone.Value).Value = vendor.Phone;
        prSheet.Cell(ExcelMap.Email.Value).Value = vendor.Email;
        prSheet.Cell(ExcelMap.PaymentTerms.Value).Value=PaymentTerm.NetTerms.Value;
        prSheet.Cell(ExcelMap.Description.Value).Value = "Consultant Computers";
        prSheet.Cell(ExcelMap.PurchaseReason.Value).Value = "Computers for HQ Consultants. One computer with windows 11 " +
                                                            "and a display. Another computer with windows 11 and a display. " +
                                                            " Also two keyboards and a mous for each computers.  " +
                                                            "Another filler line to increase the Reason For Purchase. " +
                                                            " I want to make sure the wrapping works when writing to a single sell";
        prSheet.Cell(ExcelMap.DeliveryMethod.Value).Value = ShippingType.Ground.Value;
        
        List<PurchaseItem> items = new();
        items.Add(new PurchaseItem() {
            ProductName = "Star tech 4 port video splitter/546287str", Quantity = 1, UnitCost = 45.69m
        });
        items.Add(new PurchaseItem() {
            ProductName = "Logitech Mouse/Keyboard Combo/mk432", Quantity = 1, UnitCost = 24.65m
        });
        items.Add(new PurchaseItem() {
            ProductName = "Intel I7 546214 mini pc", Quantity = 3, UnitCost = 459.45m
        });
        Console.WriteLine($"EndRow: {ExcelMap.QuantityLines.EndRow}");
        int rowCount=items.Count<ExcelMap.QuantityLines.RowCount ? items.Count:ExcelMap.QuantityLines.RowCount;
        for (int i = 0; i < rowCount; i++) {
            
            prSheet.Cell(ExcelMap.QuantityLines.Row + i, ExcelMap.QuantityLines.Column).Value = items[i].Quantity;
            prSheet.Cell(ExcelMap.ProductDescription.Row + i, ExcelMap.ProductDescription.Column).Value = items[i].ProductName;
            prSheet.Cell(ExcelMap.UnitCost.Row + i, ExcelMap.UnitCost.Column).Value = items[i].UnitCost;
            items[i].TotalCost=items[i].Quantity * items[i].UnitCost;
            prSheet.Cell(ExcelMap.ProductTotal.Row + i, ExcelMap.ProductTotal.Column).Value = items[i].Quantity * items[i].UnitCost;
        }
        wb.SaveAs(@"C:\Users\aelmendo\Documents\PurchaseRequestData\PurchaseRequestFormFilled.xlsm");
    } else {
        Console.WriteLine("Vendor not found");
    }
}*/

async Task CreateVendors() {
    string path =@"C:\Users\aelmendo\Documents\PurchaseRequestData\Vendors.txt";
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var contactDataService = new ContactDataService(client);
    /*var database = client.GetDatabase("purchase_req_db");
    var collection = database.GetCollection<Vendor>("vendors");*/
    await using var stream=File.OpenRead(path);
    using var reader=new StreamReader(stream);
    List<Vendor> vendors = [];
    while (!reader.EndOfStream) {
        //Console.WriteLine(reader.ReadLine());
        var items = reader.ReadLine()?.Split('\t');
        if (items != null && items.Length > 0) {
            Vendor vendor = new() {
                Name = items[0], 
                City = items[1],
                StreetAddress = items[2], 
                Zip = items[3],
                Country = items[4],
                State = items[5],
                Attention = items[6],
                Phone = items[7], 
                Email = ""
            };
            vendors.Add(vendor);
        }
    }
    await contactDataService.InsertMany(vendors);
    
    InternalContact internalContact = new() {
        _id=ObjectId.GenerateNewId(),
        Type = InternalContactType.CompanyMainContact,
        Name="Sensor Electronic Technology, Inc.",
        StreetAddress="110 Atlas Ct",
        City="Columbia",
        State="SC",
        Zip="29209",
        Country = "US",
        Phone="(803) 647-9757",
        Fax="(803) 647-9772",
        Email="ap@s-et.com"
    };
    await contactDataService.InsertOne(internalContact);
    Console.WriteLine("Check database");
}

async Task CreateDepartments() {
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var departmentDataService = new DepartmentDataService(client);
    List<Department> departmentList = [
        new Department(){ Name="Support", Description="IT and Engineering Support"}, 
        new Department(){ Name="Sales", Description="Sales Purchases"}, 
        new Department(){ Name="Application", Description="Application Purchases"}, 
        new Department(){ Name="Epi-R&D", Description="Epi R&D"}, 
        new Department(){ Name="Epi-Prod", Description="Epi Production"}, 
    ];
    await departmentDataService.InsertMany(departmentList);
    Console.WriteLine("Check database");
}

async Task TestSendEmail() {
    EmailService emailService = new();
}

async Task TestMongoIdString() {
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var collection = database.GetCollection<UserProfile>("user_profiles");
    UserProfile profile = new() { _id = "aelmendo", Email = "" };
    await collection.InsertOneAsync(profile);
    Console.WriteLine("Check database");
}

async Task TestMongoQueryIdString() {
    var client=new MongoClient("mongodb://172.20.3.41:27017");
    var database = client.GetDatabase("purchase_req_db");
    var collection = database.GetCollection<UserProfile>("user_profiles");
    collection.Find(e=>e._id=="aelmendo").ToList().ForEach(e=>Console.WriteLine(e._id));
}


public record ChatMessage(DateTime Timestamp,string Username,string Message);


public class UserActionAlert:IEquatable<UserActionAlert> , IComparable<UserActionAlert> {
    public string? Item { get; set; }
    public string? Message { get; set; }
    public bool Okay { get; set; }
    
    public bool Equals(UserActionAlert? other) {
        return this.Okay == other?.Okay;
    }

    public int CompareTo(UserActionAlert? other) {
        if(other == null) return -1;
            
        if(this.Okay && other.Okay) {
            return 1;
        } else if (this.Okay && !other.Okay) {
            return -1;
        } else {
            return 0;
        }
    }
}

public class FileDisplayType:SmartEnum<FileDisplayType,string> {
    public static readonly FileDisplayType PDF=new(nameof(PDF),"PDF",[".pdf"]);
    public static readonly FileDisplayType IMAGE=new(nameof(IMAGE),"Image",[".jpg",".jpeg",".png"]);
    public static readonly FileDisplayType DOC=new(nameof(DOC),"Document",[".doc",".docx"]);
    public static readonly FileDisplayType OTHER=new(nameof(OTHER),"Other",[".xls",".xlsx"]);
    public List<string> Extensions = [];

    private FileDisplayType(string name, string value,params string[] ext) : base(name, value) { }
}