# Borrowing and return workflow

1. Save and close SOLIDWORKS. The vendor documents that borrowing/returning does not work while its license is in use.
2. Connect through the authorized university network and open the official SolidNetWork License Manager Client via Tunix or the Windows Start menu.
3. In License Borrowing, choose the permitted product and return date. Use Borrow and verify its appearance in the borrowed-product list. The administrator may restrict borrowing; vendor documentation describes up to 30 days or administrator-defined limits.
4. Enter the exact displayed return date in Tunix. This stores only a local reminder for the current Windows user (no product keys, license files or authentication data). It is not license verification.
5. Use the explicit offline launch action. The unmodified SOLIDWORKS executable is solely responsible for allowing or rejecting usage.
6. To return early, reconnect, save and close SOLIDWORKS, use Return in the official client, verify the result, then clear the reminder. Clearing does not return a license.

The warning appears in the open desktop application from two calendar days before the recorded return date. No notification when closed, no automatic borrowing or renewal, no assumption of exact expiry time. If the recorded date is incorrect, use the official client as the authority. YTU permission and actual offline use remain untested.

Official SOLIDWORKS 2024 docs:
https://help.solidworks.com/2024/turkish/Installation/install_guide/c_borrowing_returning_snl_licenses.htm
https://help.solidworks.com/2024/english/SolidWorks/Install_Guide/t_borrowing_snl_licenses.htm
https://help.solidworks.com/2024/english/SolidWorks/install_guide/t_returning_borrowed_snl_licenses.htm

## 1.0.0 candidate official client workflow
The desktop now distinguishes YTU, localhost/loopback and other configured SW_D_LICENSE_FILE sources from HKCU/HKLM 32/64 and process environment, plus local TCP 25734 listener evidence. These are not actual license checkout evidence. No registry edits or activation changes. Borrow and Return are distinct actions that check whether CAD is open and both university ports are reachable; mixed or unconfirmed source leads to official Server List verification. Official 2024 client Start-menu shortcut is opened if uniquely identified, otherwise user is directed to the Start menu; no activation wizard guessing. Actual borrowing and returning remain in the vendor UI and require administrator permission. The date reminder remains user-confirmed only. The vendor documents Only use borrowed licenses in the client for faster remote startup; user may choose that option and restart CAD. Actual borrow, return and offline verification on Irmak's PC remain live test gates. The developer's existing localhost configuration means a successful CAD launch during VPN cannot establish YTU checkout provenance.

## First-use configuration and source preflight
The License panel has an expandable YTU setup section: copy the fixed university server address and open the official client instructions. No server list edits are performed by Tunix. Source evidence now includes process/user/machine environment and registry views; mixed, absent or unreadable evidence requires official client verification. A recorded date remains only a reminder, not proof of checkout. Use the official License Usage tab to select the university server and verify product availability, and License Borrowing to verify actual borrowed products. Official guidance: https://help.solidworks.com/2024/english/Installation/install_guide/t_borrowing_snl_licenses.htm .
