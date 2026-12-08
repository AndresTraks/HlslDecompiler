ps_5_0
dcl_globalFlags refactoringAllowed
dcl_sampler s0, mode_default
dcl_sampler s1, mode_comparison
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xyz
dcl_input_ps constant v1.xy
dcl_output o0
dcl_temps 2
ishl r0.xy, v1.xy, l(1, 1, 0, 0)
gather4_po_c_indexable(texture2d)(float,float,float,float) r0, v0.xyxx, r0.xyxx, t0, s1.x, v0.z
gather4_po_indexable(texture2d)(float,float,float,float) r1, v0.xyxx, v1.xyxx, t0, s0.x
mul o0, r0, r1
ret
