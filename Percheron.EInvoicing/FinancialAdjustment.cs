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
    /// Financial adjustment on document level (EXTENDED, ZUGFeRD 2.5 / Factur-X 1.09):
    /// ram:SpecifiedFinancialAdjustment with a reason and an amount.
    ///
    /// The amount is added to the amount due for payment (BR-FXEXT-CO-16):
    /// DuePayableAmount = GrandTotalAmount - TotalPrepaidAmount + RoundingAmount + sum of the adjustments.
    /// </summary>
    public class FinancialAdjustment
    {
        /// <summary>
        /// Reason of the adjustment
        /// </summary>
        public string Reason { get; set; }

        /// <summary>
        /// Amount of the adjustment (written without currency, as the Factur-X rules require)
        /// </summary>
        public decimal ActualAmount { get; set; }
    }
}
