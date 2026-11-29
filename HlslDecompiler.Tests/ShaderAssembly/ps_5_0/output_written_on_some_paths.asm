ps_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_typed_buffer (float,float,float,float) u1
dcl_input_ps linear v0.xy
dcl_input_ps constant v1.xyz
dcl_output o0.x
dcl_temps 1
ieq r0.x, v1.x, l(1)
if_nz r0.x
add o0.x, v0.x, l(5)
else
if_nz v1.z
store_uav_typed u1, v1.y, v0.x
add o0.x, v0.y, l(-77)
endif
endif
ret
