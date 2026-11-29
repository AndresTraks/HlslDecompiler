cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_buffer (float,float,float,float) t0
dcl_resource_buffer (float,float,float,float) t1
dcl_resource_buffer (float,float,float,float) t2
dcl_uav_typed_buffer (float,float,float,float) u0
dcl_input vThreadID.x
dcl_temps 1
dcl_thread_group 4, 1, 1
ld_indexable(buffer)(float,float,float,float) r0.x, vThreadID.x, t1.x
ne r0.x, r0.x, l(0)
if_nz r0.x
ld_indexable(buffer)(float,float,float,float) r0.x, vThreadID.x, t0.x
endif
ld_indexable(buffer)(float,float,float,float) r0.y, vThreadID.x, t2.x
ne r0.y, r0.y, l(0)
if_nz r0.y
store_uav_typed u0, vThreadID.x, r0.x
endif
ret
