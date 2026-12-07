/*
 * Copyright 2026 The Percheron.EInvoicing contributors
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *   http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */
namespace Percheron.EInvoicing
{
    /// <summary>
    /// Third party payment (XRechnung extension, BG-DEX-09): an amount a third party collects on behalf of the seller,
    /// e.g. mobile payment fees. It is added to the amount due (BR-DEX-09).
    ///
    /// Only UBL invoices can carry it (cac:PrepaidPayment); it requires the XRechnung extension specification
    /// identifier. UBL credit notes and CII have no place for it.
    /// </summary>
    public class ThirdPartyPayment
    {
        /// <summary>
        /// Third party payment type, BT-DEX-001
        /// </summary>
        public string TypeCode { get; set; }

        /// <summary>
        /// Third party payment amount in invoice currency, BT-DEX-002
        /// </summary>
        public decimal Amount { get; set; }

        /// <summary>
        /// Third party payment description, BT-DEX-003
        /// </summary>
        public string Description { get; set; }
    }
}
