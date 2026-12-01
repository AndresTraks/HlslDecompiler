ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[3], immediateIndexed
dcl_output o0
add o0.x, cb0[0].z, cb0[0].x
mov o0.y, cb0[0].w
mov o0.zw, cb0[2].xy
ret
