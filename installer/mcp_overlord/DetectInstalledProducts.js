var installer = new ActiveXObject("WindowsInstaller.Installer");
var upgrade = "{EA1684D4-1935-4FF8-8193-BB8098476FA6}";
var found = "";
var checked = false;
try {
  var list = installer.RelatedProducts(upgrade);
  checked = true;
  for (var i = 0; i < list.Count; i++) {
    var code = list.Item(i);
    var assign = "0";
    try { assign = installer.ProductInfo(code, "AssignmentType"); } catch (e) {}
    if (assign == "1") {
      if (found.length > 0) found += ";";
      found += code;
    }
  }
} catch (e2) {}
if (checked) {
  Session.Property("MACHINE_PRODUCTCODE") = found;
  var user = Session.Property("USER_PRODUCTCODE");
  if (user) {
    var userState = -1;
    try { userState = installer.ProductState(user); } catch (e3) {}
    if (userState != 5) Session.Property("USER_PRODUCTCODE") = "";
  }
}
