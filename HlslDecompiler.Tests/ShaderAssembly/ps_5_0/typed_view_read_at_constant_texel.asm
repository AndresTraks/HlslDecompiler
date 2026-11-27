ps_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_typed_texture2d (float,float,float,float) u1
dcl_input_ps linear v0
dcl_output o0
dcl_temps 2
ld_uav_typed_indexable(texture2d)(float,float,float,float) r0, l(0, 0, 0, 0), u1
ld_uav_typed_indexable(texture2d)(float,float,float,float) r1, l(0.000000, 0.000000, 0.000000, 0.000000), u1
mad o0, v0, r0, r1
ret
