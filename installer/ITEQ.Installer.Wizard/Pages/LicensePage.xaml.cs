using System;
using System.IO;
using System.Windows.Controls;
using System.Windows;

namespace ITEQ.Installer.Wizard.Pages
{
    public partial class LicensePage : Page
    {
        public LicensePage()
        {
            InitializeComponent();
            AcceptCheckBox.Checked += (s, e) => NextButton.IsEnabled = true;
            AcceptCheckBox.Unchecked += (s, e) => NextButton.IsEnabled = false;
            LoadLicenseAgreement();
        }

        private void LoadLicenseAgreement()
        {
            try
            {
                // Try to load from the LICENSE_AGREEMENT.txt file in the application directory
                string licenseFile = Path.Combine(AppContext.BaseDirectory, "LICENSE_AGREEMENT.txt");
                if (File.Exists(licenseFile))
                {
                    LicenseTextBox.Text = File.ReadAllText(licenseFile);
                }
                else
                {
                    // Fallback to embedded text if file not found
                    LicenseTextBox.Text = GetDefaultLicenseText();
                }
            }
            catch (Exception ex)
            {
                LicenseTextBox.Text = "Error loading license agreement: " + ex.Message + "\n\n" + GetDefaultLicenseText();
            }
        }

        private string GetDefaultLicenseText()
        {
            return @"ITEQ ENTERPRISE SYSTEM - END USER LICENSE AGREEMENT (EULA)

Version 1.0 | © 2026 ITEQ Solutions Ltd. All Rights Reserved.

IMPORTANT: READ CAREFULLY BEFORE INSTALLING OR USING THIS SOFTWARE

This End User License Agreement (""Agreement"") is a legal agreement between you and ITEQ Solutions Ltd (""Company"") for the ITEQ Enterprise System software.

1. GRANT OF LICENSE
The Company grants you a limited, non-exclusive, non-transferable license to use the Software solely for your internal business purposes, subject to the terms and conditions of this Agreement.

2. LICENSE LIMITATIONS
You may NOT:
- Copy, modify, adapt, translate, or create derivative works of the Software
- Reverse engineer, decompile, disassemble, or otherwise attempt to derive the source code
- Rent, lease, lend, or transfer the Software or any rights therein
- Remove or alter any proprietary notices, labels, or marks on the Software

3. INTELLECTUAL PROPERTY RIGHTS
All title, ownership, intellectual property rights, and patents related to the Software are retained by the Company or its licensors.

4. DISCLAIMER OF WARRANTIES
TO THE MAXIMUM EXTENT PERMITTED BY LAW, THE SOFTWARE IS PROVIDED ""AS IS"" WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED.

5. LIMITATION OF LIABILITY
IN NO EVENT SHALL THE COMPANY BE LIABLE FOR ANY INDIRECT, INCIDENTAL, SPECIAL, CONSEQUENTIAL, OR PUNITIVE DAMAGES.

6. DATA PROTECTION AND PRIVACY
Your use of the Software may involve the processing of personal data in accordance with applicable laws and regulations.

7. GOVERNING LAW
This Agreement shall be governed by the laws of England and Wales.

By clicking ""I accept the terms"" during installation, you acknowledge that you have read this Agreement and agree to be bound by its terms.";
        }

        private void Next_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new InstallTypePage());
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }
    }
}