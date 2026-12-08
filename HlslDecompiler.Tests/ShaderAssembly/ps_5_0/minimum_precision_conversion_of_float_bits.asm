ps_5_0
dcl_globalFlags refactoringAllowed | enableMinimumPrecision
dcl_resource_buffer (float,float,float,float) t0
dcl_input_ps linear v0.x
dcl_input_ps linear v1.x
dcl_output o0
dcl_temps 2
ftou r0.x, v0.x
ld_indexable(buffer)(float,float,float,float) r0.xy, r0.xx, t0.xy
itof r1.xy, r0.xy
mul r1.xy, r1.xy, v1.xx
mov o0.xy, r1.xy
mov o0.zw, l(0, 0, 0, 1)
ret
