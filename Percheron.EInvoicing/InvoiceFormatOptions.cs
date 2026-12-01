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
using System;
using System.Collections.Generic;
using System.Text;

namespace Percheron.EInvoicing
{
    public sealed class InvoiceFormatOptions
    {
        public List<string> XmlHeaderComments { get; set; } = new List<string>();
        public bool IncludeXmlComments { get; internal set; } = false;
        public bool AutomaticallyCleanInvalidCharacters { get; internal set; } = false;

        /// <summary>
        /// Skips the built-in plausibility checks (profile restrictions, XRechnung BR-DE rules) before saving.
        /// Only meant as an escape hatch, e.g. if a check is stricter than the current official rules
        /// or for deliberately invalid test documents. Default: false, every save is validated.
        /// </summary>
        public bool SkipValidation { get; internal set; } = false;


        internal InvoiceFormatOptions Clone()
        {
            return new InvoiceFormatOptions
            {
                XmlHeaderComments = new List<string>(this.XmlHeaderComments),
                IncludeXmlComments = this.IncludeXmlComments,
                AutomaticallyCleanInvalidCharacters = this.AutomaticallyCleanInvalidCharacters,
                SkipValidation = this.SkipValidation
            };
        } // !Clone()
    }
}
