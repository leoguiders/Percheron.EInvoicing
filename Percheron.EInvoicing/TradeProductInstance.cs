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
    /// Individual instance of a traded product (EXTENDED, BG-X-84), e.g. a machine with its serial number.
    /// </summary>
    public class TradeProductInstance
    {
        /// <summary>
        /// Batch (lot) identifier
        /// </summary>
        public string BatchID { get; set; }

        /// <summary>
        /// Serial number assigned by the supplier, BT-X-307
        /// </summary>
        public string SupplierAssignedSerialID { get; set; }
    }
}
