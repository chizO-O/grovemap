# Final lab rubric: real API CRUD/search/validation checks; no existing record is edited.
# Run only on your backed-up, disposable, localhost/local-only lab databases.
param(
    [string]$Api = 'http://localhost:5080',
    [string]$OwnerA = 'admin',
    [string]$OwnerB = 'adminb',
    [string]$OwnerC = 'adminc',
    [switch]$Require200,
    [switch]$RequireSampleLinks
)
$ErrorActionPreference = 'Stop'
$Api = $Api.TrimEnd('/')
$uri = [uri]$Api
if (-not $uri.IsAbsoluteUri -or $uri.Host -notin @('localhost','127.0.0.1','::1','[::1]')) {
    throw 'Use a local disposable API only.'
}
if ((Read-Host 'This creates and deletes temporary LAB-RUBRIC records in local databases; audit entries remain. Back up first and type LAB') -cne 'LAB') { return }

function Check([string]$Name, [bool]$Passed) {
    if (!$Passed) { throw "FAIL $Name" }
    Write-Host "PASS $Name" -ForegroundColor Green
}
function Login([string]$Name) {
    $secret = Read-Host "Password for $Name" -AsSecureString
    $password = [pscredential]::new($Name,$secret).GetNetworkCredential().Password
    try {
        Invoke-RestMethod "$Api/api/auth/login" -Method Post -ContentType 'application/json' -Body (@{username=$Name;password=$password}|ConvertTo-Json)
    } finally { $password=$null; $secret=$null }
}
function Call([string]$Path, $Session, [int]$Branch=0, [string]$Method='Get', $Body=$null) {
    $headers = @{}
    if ($null -ne $Session) { $headers.Authorization = "Bearer $($Session.token)" }
    if ($Branch -gt 0) { $headers['X-Branch-Id'] = "$Branch" }
    $argsForRequest = @{Uri="$Api/$Path";Headers=$headers;Method=$Method}
    if ($null -ne $Body) {
        $argsForRequest.ContentType='application/json'
        $argsForRequest.Body=$Body|ConvertTo-Json -Depth 15
    }
    $result = Invoke-RestMethod @argsForRequest
    foreach ($item in @($result)) { if ($null -ne $item) { $item } }
}
function Reject([string]$Name, [int]$Status, [scriptblock]$Action) {
    try { $null = & $Action }
    catch {
        $actual = if ($null -ne $_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }
        Check "$Name (expected HTTP $Status; got $actual)" ($actual -eq $Status)
        return
    }
    Check "$Name (expected HTTP $Status)" $false
}
function FindById([string]$Route, $Session, [int]$Branch, [int]$Id, [string]$Term) {
    $encoded = [uri]::EscapeDataString($Term)
    @(Call "${Route}?search=$encoded" $Session $Branch | Where-Object {$_.id -eq $Id})
}
function TestScope($Session, [int]$Branch, [int]$OtherBranch) {
    $tier = $Session.tier
    $key = 'LAB-RUBRIC-' + [guid]::NewGuid().ToString('N').Substring(0,10)
    $term = "$key O'Connor"
    $today = (Get-Date).ToString('yyyy-MM-dd')
    $tomorrow = (Get-Date).AddDays(1).ToString('yyyy-MM-dd')
    $cleanup = [System.Collections.Generic.List[string]]::new()
    $tag = "$tier / branch $Branch"
    Write-Host "`n--- $tag ---" -ForegroundColor Cyan
    try {
        $customerBody = @{firstName=$key;lastName="O'Connor";email='lab@example.com';phone='09123456789';houseUnit='12';streetName='Test Street';barangay='Lab Barangay';city='Lab City';province='Lab Province';postalCode='8000';country='Philippines'}
        $invalid = $customerBody.Clone(); $invalid.firstName=''
        Reject "$tag rejects blank first name" 400 {Call 'api/customers' $Session $Branch 'Post' $invalid}
        $invalid = $customerBody.Clone(); $invalid.email='invalid@'
        Reject "$tag rejects malformed email" 400 {Call 'api/customers' $Session $Branch 'Post' $invalid}
        $invalid = $customerBody.Clone(); $invalid.streetName=('x'*101)
        Reject "$tag rejects oversized street name" 400 {Call 'api/customers' $Session $Branch 'Post' $invalid}
        $customer = Call 'api/customers' $Session $Branch 'Post' $customerBody
        $cleanup.Add("api/customers/$($customer.id)")
        Check "$tag normalized identity returned" ($customer.firstName -eq $key -and $customer.lastName -eq "O'Connor" -and $customer.fullName -eq $term -and $customer.city -eq 'Lab City')
        $byStreet=@(FindById 'api/customers' $Session $Branch $customer.id 'Test Street')
        Check "$tag street search and address composition" ($byStreet.Count -eq 1 -and $byStreet[0].address -like '*Lab Barangay*' -and $byStreet[0].postalCode -eq '8000')
        Check "$tag create & search exact customer with apostrophe" ((@(FindById 'api/customers' $Session $Branch $customer.id $term)).Count -eq 1)
        if ($Branch -gt 0) {
            Check "$tag records branch ID" ($customer.branchId -eq $Branch)
            if ($OtherBranch -gt 0) {
                Check "$tag search in sibling branch excludes customer" ((@(FindById 'api/customers' $Session $OtherBranch $customer.id $term)).Count -eq 0)
                Reject "$tag sibling workspace cannot update customer" 404 {Call "api/customers/$($customer.id)" $Session $OtherBranch 'Put' $customerBody}
            }
        }
        # A successful search for an unmatched term should return an empty list, not a server error.
        Check "$tag unmatched search returns no results" (@(Call "api/customers?search=$([guid]::NewGuid().ToString('N'))" $Session $Branch).Count -eq 0)
        $customerBody.lastName="Updated"; $customerBody.email=''
        $null=Call "api/customers/$($customer.id)" $Session $Branch 'Put' $customerBody
        $found=@(FindById 'api/customers' $Session $Branch $customer.id "$key Updated")
        Check "$tag update persists and optional email clears" ($found.Count -eq 1 -and [string]::IsNullOrEmpty($found[0].email) -and $found[0].firstName -eq $key -and $found[0].lastName -eq 'Updated' -and $found[0].barangay -eq 'Lab Barangay')

        $inquiryBody=@{customerId=$customer.id;serviceRequested='Document Printing';inquiryDate=$today;description="$key Inquiry";status='Open'}
        $invalid=$inquiryBody.Clone(); $invalid.status='INVALID'
        Reject "$tag rejects invalid inquiry status" 400 {Call 'api/inquiries' $Session $Branch 'Post' $invalid}
        $invalid=$inquiryBody.Clone(); $invalid.inquiryDate=$tomorrow
        Reject "$tag rejects future inquiry date" 400 {Call 'api/inquiries' $Session $Branch 'Post' $invalid}
        $inquiry=Call 'api/inquiries' $Session $Branch 'Post' $inquiryBody
        $cleanup.Add("api/inquiries/$($inquiry.id)")
        Check "$tag inquiry searchable" ((@(FindById 'api/inquiries' $Session $Branch $inquiry.id $key)).Count -eq 1)
        $inquiryBody.status='Resolved'
        $null=Call "api/inquiries/$($inquiry.id)" $Session $Branch 'Put' $inquiryBody
        Check "$tag inquiry update persisted" ((@(FindById 'api/inquiries' $Session $Branch $inquiry.id $key))[0].status -eq 'Resolved')

        $followBody=@{customerId=$customer.id;subject="$key Follow-up";notes='Temporary';dueDate=$tomorrow;status='Pending'}
        $invalid=$followBody.Clone(); $invalid.notes=('x'*1001)
        Reject "$tag rejects oversized follow-up notes" 400 {Call 'api/followups' $Session $Branch 'Post' $invalid}
        $follow=Call 'api/followups' $Session $Branch 'Post' $followBody
        $cleanup.Add("api/followups/$($follow.id)")
        $followBody.subject="$key Follow-up revised"
        $null=Call "api/followups/$($follow.id)" $Session $Branch 'Put' $followBody
        $null=Call "api/followups/$($follow.id)/done" $Session $Branch 'Put' @{}
        Check "$tag follow-up update and done persisted" ((@(FindById 'api/followups' $Session $Branch $follow.id 'Follow-up revised') | Select-Object -First 1).status -eq 'Done')

        $service=Call 'api/printorders/services' $Session $Branch | Where-Object {$_.unitPrice -gt 0} | Select-Object -First 1
        Check "$tag active printing service" ($null -ne $service)
        $line=@{printServiceId=$service.id;quantity=1;width=1;height=1;specification=$key}
        $orderBody=@{customerId=$customer.id;syncId=[guid]::NewGuid().ToString();orderDate=$today;fulfillmentMethod='Pickup';deliveryAddress='';notes=$key;discount=0;items=@($line)}
        $invalid=$orderBody.Clone(); $invalid.items=@()
        Reject "$tag rejects order without items" 400 {Call 'api/printorders' $Session $Branch 'Post' $invalid}
        $order=Call 'api/printorders' $Session $Branch 'Post' $orderBody
        $cleanup.Add("api/printorders/$($order.id)")
        Check "$tag order number searchable" ((@(FindById 'api/printorders' $Session $Branch $order.id $order.orderNumber)).Count -eq 1)
        $line.quantity=2
        $order=Call "api/printorders/$($order.id)" $Session $Branch 'Put' $orderBody
        $readOrder=Call "api/printorders/$($order.id)" $Session $Branch
        Check "$tag order quantity & server-calculated total persisted" ($readOrder.items[0].quantity -eq 2 -and $readOrder.totalAmount -gt 0)

        foreach ($type in @('Complaint','Feedback')) {
            $reviewBody=@{customerId=$customer.id;printOrderId=$order.id;type=$type;subject="$key $type";details='Temporary';rating=0;status='Pending';dateRecorded=$today}
            if ($type -eq 'Feedback') { $reviewBody.rating=5 }
            $invalid=$reviewBody.Clone(); $invalid.printOrderId=$null
            Reject "$tag rejects unbacked $type" 400 {Call 'api/returnsfeedback' $Session $Branch 'Post' $invalid}
            $lookup=@(Call 'api/returnsfeedback/orders' $Session $Branch | Where-Object {$_.id -eq $order.id})
            Check "$tag order lookup returns saved purchase number for $type" ($lookup.Count -eq 1 -and $lookup[0].orderNumber -eq $order.orderNumber -and $lookup[0].customerId -eq $customer.id)
            $review=Call 'api/returnsfeedback' $Session $Branch 'Post' $reviewBody
            $cleanup.Add("api/returnsfeedback/$($review.id)")
            $reviewBody.details='Temporary revised'
            $null=Call "api/returnsfeedback/$($review.id)" $Session $Branch 'Put' $reviewBody
            $readReview=@(FindById 'api/returnsfeedback' $Session $Branch $review.id $order.orderNumber)
            Check "$tag $type search by purchase order & verified update" ($readReview.Count -eq 1 -and $readReview[0].printOrderId -eq $order.id -and $readReview[0].orderNumber -eq $order.orderNumber -and $readReview[0].orderLinkStatus -eq 'Verified' -and $readReview[0].details -eq 'Temporary revised')
        }
        Reject "$tag protects linked order from deletion" 400 {Call "api/printorders/$($order.id)" $Session $Branch 'Delete'}
        Reject "$tag protects linked customer from deletion" 400 {Call "api/customers/$($customer.id)" $Session $Branch 'Delete'}

        if ($tier -eq 'Analytics' -or $tier -eq 'Enterprise') {
            $leadBody=@{fullName="$key Lead";contact='Lab';serviceInterest='Document Printing';source='Walk-in';stage='New';notes='Temporary'}
            $lead=Call 'api/leads' $Session $Branch 'Post' $leadBody
            $cleanup.Add("api/leads/$($lead.id)")
            $leadBody.stage='Converted'
            $null=Call "api/leads/$($lead.id)" $Session $Branch 'Put' $leadBody
            Check "$tag lead conversion persisted" ((@(FindById 'api/leads' $Session $Branch $lead.id $key))[0].stage -eq 'Converted')

            $inventoryBody=@{itemCode=$key;name="$key Stock";category='Paper';unit='pc';unitPrice=2.5;quantityOnHand=5;reorderLevel=1}
            $invalid=$inventoryBody.Clone(); $invalid.unitPrice=1.001
            Reject "$tag rejects excess decimal precision" 400 {Call 'api/inventory' $Session $Branch 'Post' $invalid}
            $inventory=Call 'api/inventory' $Session $Branch 'Post' $inventoryBody
            $cleanup.Add("api/inventory/$($inventory.id)")
            Reject "$tag rejects duplicate stock code" 400 {Call 'api/inventory' $Session $Branch 'Post' $inventoryBody}
            $inventoryBody.quantityOnHand=8
            $null=Call "api/inventory/$($inventory.id)" $Session $Branch 'Put' $inventoryBody
            Check "$tag server search and stock update" ((@(FindById 'api/inventory' $Session $Branch $inventory.id $key))[0].quantityOnHand -eq 8)

            $machineBody=@{equipmentCode=$key;name="$key Machine";type='Printer';model='Temporary';status='Operational'}
            $machine=Call 'api/equipment' $Session $Branch 'Post' $machineBody
            $cleanup.Add("api/equipment/$($machine.id)")
            $machineBody.status='Maintenance'
            $null=Call "api/equipment/$($machine.id)" $Session $Branch 'Put' $machineBody
            Check "$tag equipment search and status update" ((@(FindById 'api/equipment' $Session $Branch $machine.id $key))[0].status -eq 'Maintenance')
        } else {
            Reject "$tag rejects unentitled analytics" 403 {Call 'api/dashboard/overview' $Session $Branch}
            Reject "$tag rejects unentitled inventory" 403 {Call 'api/inventory' $Session $Branch}
        }

        # Reverse order deletion: only the IDs created by this run. Verify that each disappears.
        for ($i=$cleanup.Count-1; $i -ge 0; $i--) {
            $path=$cleanup[$i]
            $null=Call $path $Session $Branch 'Delete'
            $route=$path.Substring(0,$path.LastIndexOf('/'))
            $id=[int]$path.Substring($path.LastIndexOf('/')+1)
            $cleanup.RemoveAt($i)
            $remaining=@(Call $route $Session $Branch | Where-Object {$_.id -eq $id})
            Check "$tag delete $path persisted" ($remaining.Count -eq 0)
        }
    }
    finally {
        for ($i=$cleanup.Count-1; $i -ge 0; $i--) {
            $path=$cleanup[$i]
            try { $null=Call $path $Session $Branch 'Delete' }
            catch { Write-Warning "Cleanup not confirmed: $tag $path. Check this LAB-RUBRIC record manually." }
        }
    }
}

Reject 'Unauthenticated CRUD request' 401 {Call 'api/customers' $null}
$sessions=@((Login $OwnerA),(Login $OwnerB),(Login $OwnerC))
$expected=@('Basic','Analytics','Enterprise')
for ($n=0;$n -lt $sessions.Count;$n++) {
    $s=$sessions[$n]
    Check "$($expected[$n]) owner login" ($s.role -eq 'AdminOwner' -and $s.tier -eq $expected[$n])
    $sync=Call 'api/sync/status' $s
    Check "$($s.tier) disconnected from any cloud database" ($sync.databaseMode -eq 'Local' -and $sync.cloudConfigured -eq $false)
}
foreach ($s in $sessions) {
    $branches=@(0)
    if ($s.tier -eq 'Enterprise') {
        $branches=@(Call 'api/branches' $s | Where-Object {$_.isActive} | ForEach-Object {[int]$_.id})
        Check 'Enterprise has at least two active branches' ($branches.Count -ge 2)
    }
    foreach ($branch in $branches) {
        $other=0
        if ($s.tier -eq 'Enterprise') { $other=[int]($branches | Where-Object {$_ -ne $branch} | Select-Object -First 1) }
        TestScope $s $branch $other
    }

    if ($RequireSampleLinks) {
        foreach ($branch in $branches) {
            $sampleRows=@(Call 'api/returnsfeedback' $s $branch | Where-Object {$_.demoFixtureKind})
            $lookup=@(Call 'api/returnsfeedback/orders' $s $branch)
            foreach($row in $sampleRows) {
                $order=@($lookup | Where-Object {$_.id -eq $row.printOrderId -and $_.customerId -eq $row.customerId})
                Check "$($s.tier) B$branch sample #$($row.id) shows actual PO" ($row.orderLinkStatus -eq 'Verified' -and $order.Count -eq 1 -and $row.orderNumber -eq $order[0].orderNumber)
            }
            Write-Host "$($s.tier) B$branch: $($sampleRows.Count) recognized original sample rows checked."
        }
    }

    if ($Require200) {
        $orders=0; $inquiries=0; $complaints=0; $feedback=0
        foreach ($branch in $branches) {
            $orders+=@(Call 'api/printorders' $s $branch | Where-Object {$_.status -ne 'Cancelled'}).Count
            $inquiries+=@(Call 'api/inquiries' $s $branch).Count
            $records=@(Call 'api/returnsfeedback' $s $branch | Where-Object {$_.orderLinkStatus -eq 'Verified'})
            $complaints+=@($records | Where-Object {$_.type -eq 'Complaint'}).Count
            $feedback+=@($records | Where-Object {$_.type -eq 'Feedback'}).Count
        }
        $total=$orders+$inquiries+$complaints+$feedback
        Write-Host "$($s.tier) verified transaction count: $total (orders $orders; inquiries $inquiries; complaints $complaints; feedback $feedback)"
        Check "$($s.tier) has at least 200 combined records" ($total -ge 200)
    }
}
Write-Host 'PASS: final lab API acceptance checks. Run the PDF/UI checks and manual role/policy/campaign demonstration separately.' -ForegroundColor Green
