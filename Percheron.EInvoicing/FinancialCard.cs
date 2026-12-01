/*
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at
 * 
 *   http://www.apache.org/licenses/LICENSE-2.0
 * 
 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace Percheron.EInvoicing
{
    /// <summary>
    ///     Payment card information.
    /// </summary>
    public class FinancialCard
    {
        /// <summary>
        ///     Payment card primary account number.
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        ///     Payment card holder name.
        /// </summary>
        public string CardholderName { get; set; }

        /// <summary>
        ///     Payment card network (e.g. VISA, MasterCard). UBL only (cac:CardAccount/cbc:NetworkID), there is no
        ///     EN 16931 business term for it. The UBL schema requires the element; if this is empty, the UBL writer uses
        ///     the placeholder "mapped-from-cii" like the KoSIT XRechnung test suite.
        /// </summary>
        public string NetworkId { get; set; }
    }
}