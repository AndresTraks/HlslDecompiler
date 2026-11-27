cs_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_typed_buffer (sint,sint,sint,sint) u0
dcl_uav_typed_buffer (uint,uint,uint,uint) u1
dcl_input vThreadID.x
dcl_thread_group 8, 1, 1
store_uav_typed u0, vThreadID.x, l(NaN, NaN, NaN, NaN)
store_uav_typed u1, vThreadID.x, l(0.000000, 0.000000, 0.000000, 0.000000)
ret
