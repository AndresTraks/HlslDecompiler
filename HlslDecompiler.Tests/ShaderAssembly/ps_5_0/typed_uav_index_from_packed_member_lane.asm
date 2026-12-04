ps_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_typed_texture2d (float,float,float,float) u3
dcl_uav_typed_texture1d (float,float,float,float) u5
dcl_input_ps constant v0.x
dcl_input_ps constant v0.zw
dcl_output o0
dcl_temps 3
ld_uav_typed_indexable(texture1d)(float,float,float,float) r0, v0.z, u5
ld_uav_typed_indexable(texture1d)(float,float,float,float) r1, v0.x, u5
ld_uav_typed_indexable(texture2d)(float,float,float,float) r2, v0.zwww, u3
add r0, r0, r2
add r0, r1, r0
store_uav_typed u5, v0.z, r0
mov o0, r0
ret
