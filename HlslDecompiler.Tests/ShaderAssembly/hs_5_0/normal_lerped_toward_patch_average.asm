hs_5_0
hs_decls
dcl_input_control_point_count 3
dcl_output_control_point_count 3
dcl_tessellator_domain domain_tri
dcl_tessellator_partitioning partitioning_integer
dcl_tessellator_output_primitive output_triangle_cw
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
hs_control_point_phase
dcl_input vOutputControlPointID
dcl_input v[3][0].xyz
dcl_input v[3][1].xyz
dcl_output o0.xyz
dcl_output o1.xyz
dcl_temps 2
mov r0.w, l(1)
mov r1.x, vOutputControlPointID
mov r0.xyz, v[r1.x][0].xyz
dp4 o0.x, r0, cb0[0]
dp4 o0.y, r0, cb0[1]
dp4 o0.z, r0, cb0[2]
add r0.xyz, v[1][1].xyz, v[0][1].xyz
add r0.xyz, r0.xyz, v[2][1].xyz
mad r0.xyz, r0.xyz, l(0.333333343, 0.333333343, 0.333333343, 0), -v[r1.x][1].xyz
mad r0.xyz, r0.xyz, l(0.25, 0.25, 0.25, 0), v[r1.x][1].xyz
dp3 r0.w, r0.xyz, r0.xyz
rsq r0.w, r0.w
mul o1.xyz, r0.www, r0.xyz
ret
hs_fork_phase
dcl_hs_fork_phase_instance_count 3
dcl_input vForkInstanceID
dcl_output_siv o0.x, finalTriUeq0EdgeTessFactor
dcl_output_siv o1.x, finalTriVeq0EdgeTessFactor
dcl_output_siv o2.x, finalTriWeq0EdgeTessFactor
dcl_temps 1
dcl_indexrange o0 3
mov r0.x, vForkInstanceID.x
mov o[r0.x].x, cb0[4].x
ret
hs_fork_phase
dcl_output_siv o3.x, finalTriInsideTessFactor
mov o3.x, cb0[4].x
ret
