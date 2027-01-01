import os,subprocess
E="/tmp/claude-0/s/554588943032/scratchpad/wt/town/engine"
ENV={**os.environ,"MSBUILDDISABLENODEREUSE":"1","DOTNET_CLI_USE_MSBUILD_SERVER":"0","VK_DRIVER_FILES":"/usr/share/vulkan/icd.d/lvp_icd.json","VK_ICD_FILENAMES":"/usr/share/vulkan/icd.d/lvp_icd.json","ALSOFT_DRIVERS":"null"}
def sh(c): return subprocess.run(["bash","-c","source Tools/Scripts/env.sh >/dev/null 2>&1; "+c],cwd=E,env=ENV,capture_output=True,text=True).stdout
