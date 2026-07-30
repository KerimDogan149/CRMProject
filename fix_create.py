import os

path = 'Views/Termin/Create.cshtml'

try:
    with open(path, 'r', encoding='utf-8-sig') as f:
        content = f.read()
except UnicodeDecodeError:
    with open(path, 'r', encoding='windows-1254') as f:
        content = f.read()

content = content.replace(
    '<input type=\"text\" name=\"customerAddress\" id=\"customerAddressInput\" class=\"form-control bg-dark text-white border-info\" value=\"@ViewBag.CustAddr\" oninput=\"updateMapDebounced()\">',
    '<input type=\"text\" name=\"customerAddress\" id=\"customerAddressInput\" class=\"form-control bg-dark text-white border-info\" value=\"@ViewBag.CustAddr\" readonly>'
)
content = content.replace(
    '<input type=\"text\" name=\"customerCity\" id=\"customerCityInput\" class=\"form-control bg-dark text-white border-info\" value=\"@ViewBag.CustCity\" oninput=\"updateMapDebounced()\">',
    '<input type=\"text\" name=\"customerCity\" id=\"customerCityInput\" class=\"form-control bg-dark text-white border-info\" value=\"@ViewBag.CustCity\" readonly>'
)
content = content.replace(
    '<input type=\"text\" name=\"customerState\" id=\"customerStateInput\" class=\"form-control bg-dark text-white border-info\" value=\"@ViewBag.CustState\" oninput=\"updateMapDebounced()\">',
    '<input type=\"text\" name=\"customerState\" id=\"customerStateInput\" class=\"form-control bg-dark text-white border-info\" value=\"@ViewBag.CustState\" readonly>'
)
content = content.replace(
    '<input type=\"text\" name=\"customerZip\" id=\"customerZipInput\" class=\"form-control bg-dark text-white border-info\" value=\"@ViewBag.CustZip\" oninput=\"updateMapDebounced()\">',
    '<input type=\"text\" name=\"customerZip\" id=\"customerZipInput\" class=\"form-control bg-dark text-white border-info\" value=\"@ViewBag.CustZip\" readonly>'
)
content = content.replace(
    'Current Address (If you edit, the customer''s permanent address will also be updated):',
    'Customer''s Registered Address (Read-only):'
)

with open(path, 'w', encoding='utf-8-sig') as f:
    f.write(content)
