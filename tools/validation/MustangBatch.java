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

import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;

import org.mustangproject.validator.ZUGFeRDValidator;

/**
 * Validates many files with Mustang in one JVM.
 * Usage: java -cp mustang.jar MustangBatch.java list-file out-dir
 * Writes out-dir/NNNN.xml (Mustang report) and prints "NNNN<TAB>path" per file.
 */
public class MustangBatch {
    public static void main(String[] args) throws Exception {
        List<String> files = Files.readAllLines(Path.of(args[0]), StandardCharsets.UTF_8);
        Path out = Path.of(args[1]);
        Files.createDirectories(out);
        int i = 0;
        for (String f : files) {
            if (f.isBlank()) continue;
            i++;
            String id = String.format("%04d", i);
            String report;
            try {
                ZUGFeRDValidator v = new ZUGFeRDValidator();
                report = v.validate(f);
            } catch (Throwable t) {
                report = "<validation><exception>" + t.toString().replace("&", "&amp;").replace("<", "&lt;") + "</exception></validation>";
            }
            Files.writeString(out.resolve(id + ".xml"), report, StandardCharsets.UTF_8);
            System.out.println(id + "\t" + f);
        }
    }
}
