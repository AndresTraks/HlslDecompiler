ps_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_typed_texture2d (float,float,float,float) u1
dcl_uav_typed_buffer (uint,uint,uint,uint) u2
dcl_input_ps_siv linear noperspective v0.xyz, position
dcl_input_ps_sgv constant v1.x, primitive_id
dcl_input_ps_sgv constant v2.x, is_front_face
dcl_input_ps_sgv constant v2.y, sampleIndex
dcl_output o0
dcl_temps 2
ftou r0, v0.xyyy
atomic_umax u2, l(0), v1.x
if_z v2.x
iadd r1.x, v2.y, l(1)
atomic_iadd u2, r1.x, l(1)
endif
ld_uav_typed_indexable(texture2d)(float,float,float,float) r1.x, r0.x, u1.x
min r1.x, r1.x, v0.z
store_uav_typed u1, r0, r1.x
movc o0, v2.x, l(1, 1, 1, 1), l(0.5, 0.5, 0.5, 0.5)
ret
