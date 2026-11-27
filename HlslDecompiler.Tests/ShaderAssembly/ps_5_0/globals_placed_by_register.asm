ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[3], immediateIndexed
dcl_input_ps_siv linear noperspective v0.xy, position
dcl_output o0
mad o0.xy, v0.xy, cb0[2].xx, cb0[0].xy
mov o0.z, cb0[1].x
mov o0.w, l(1)
ret
