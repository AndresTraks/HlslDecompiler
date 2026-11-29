ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[3], immediateIndexed
dcl_input_ps linear v0
dcl_output o0
mul o0.x, v0.x, cb0[0].x
mul o0.yz, v0.yz, cb0[1].xz
mul o0.w, v0.w, cb0[2].z
ret
