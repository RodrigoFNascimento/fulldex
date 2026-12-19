# Third-party notices

FullDex's own source code is licensed under the [MIT License](LICENSE). FullDex builds include the third-party packages listed below. Because PKHeX.Core is licensed under the GNU General Public License version 3 or later, a FullDex build as a whole is distributed under the terms of the [GNU GPL version 3 or later](licenses/GPL-3.0.txt).

The source code for each FullDex build is available from the FullDex repository at the commit or tag the build was made from. The source code for each package is available from the repository listed for it.

## Packages

| Package | Version | License | Source |
| --- | --- | --- | --- |
| PKHeX.Core | 25.11.30 | GPL-3.0-or-later | <https://github.com/kwsch/PKHeX> |
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent | 11.3.23 | MIT | <https://github.com/AvaloniaUI/Avalonia> |
| CommunityToolkit.Mvvm | 8.4.0 | MIT | <https://github.com/CommunityToolkit/dotnet> |
| Velopack | 1.2.161 | MIT | <https://github.com/velopack/velopack> |

These packages bring in further packages, such as SkiaSharp and HarfBuzzSharp for rendering. Each package carries its own license and notices in its NuGet package.

## PKHeX.Core

PKHeX.Core is developed by the PKHeX contributors and is licensed under the GNU General Public License version 3 or later. The license text is in [licenses/GPL-3.0.txt](licenses/GPL-3.0.txt).

FullDex uses PKHeX.Core to read save files. PKHeX.Core is not affiliated with FullDex.

## Avalonia

    The MIT License (MIT)
    
    Copyright (c) AvaloniaUI OÜ
    All Rights Reserved
    
    Permission is hereby granted, free of charge, to any person obtaining a copy
    of this software and associated documentation files (the "Software"), to deal
    in the Software without restriction, including without limitation the rights
    to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
    copies of the Software, and to permit persons to whom the Software is
    furnished to do so, subject to the following conditions:
    
    The above copyright notice and this permission notice shall be included in all
    copies or substantial portions of the Software.
    
    THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
    IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
    FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
    AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
    LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
    OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
    SOFTWARE.

## .NET Community Toolkit

    # .NET Community Toolkit
    
    Copyright © .NET Foundation and Contributors
    
    All rights reserved.
    
    ## MIT License (MIT)
    
    Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the “Software”), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
    
    The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
    
    THE SOFTWARE IS PROVIDED *AS IS*, WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NON-INFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

## Velopack

The Windows packages also include Velopack's update program, `Update.exe`.

    Copyright © 2021 Caelan Sayler
    Copyright © 2024 Velopack Ltd.
    
    Permission is hereby granted,  free of charge,  to any person obtaining a
    copy of this software and associated documentation files (the "Software"),
    to deal in the Software without restriction, including without limitation
    the rights to  use, copy, modify, merge, publish, distribute, sublicense,
    and/or sell copies of the Software, and to permit persons to whom the
    Software is furnished to do so, subject to the following conditions:
    
    The above copyright notice and this permission notice shall be included in
    all copies or substantial portions of the Software.
    
    THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
    IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
    FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
    AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
    LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
    FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER
    DEALINGS IN THE SOFTWARE.

## Data services used at runtime

FullDex downloads data from PokéAPI and sprites from PokéSprite while it runs, and doesn't include them in its builds. See the [legal and data policy](docs/legal-and-data.md) for their terms.
