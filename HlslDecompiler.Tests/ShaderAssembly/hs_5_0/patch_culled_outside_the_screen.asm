hs_5_0
hs_decls
dcl_input_control_point_count 3
dcl_output_control_point_count 3
dcl_tessellator_domain domain_tri
dcl_tessellator_partitioning partitioning_integer
dcl_tessellator_output_primitive output_triangle_ccw
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
hs_control_point_phase
dcl_input vOutputControlPointID
dcl_input v[3][0].xyz
dcl_input v[3][1].xyz
dcl_output o0.xyz
dcl_output o1.xyz
dcl_temps 1
mov r0.x, vOutputControlPointID
mov o0.xyz, v[r0.x][0].xyz
dp3 r0.y, v[r0.x][1].xyz, v[r0.x][1].xyz
rsq r0.y, r0.y
mul o1.xyz, r0.yyy, v[r0.x][1].xyz
ret
hs_fork_phase
dcl_input vicp[3][0].x
dcl_input vicp[3][1].x
dcl_output o0.y
dcl_temps 1
mad r0.x, vicp[0][1].x, l(0.100000001), vicp[0][0].x
mad r0.y, vicp[1][1].x, l(0.100000001), vicp[1][0].x
add r0.x, r0.y, r0.x
mad r0.y, vicp[2][1].x, l(0.100000001), vicp[2][0].x
add r0.x, r0.y, r0.x
mul o0.y, r0.x, l(0.333333343)
ret
hs_fork_phase
dcl_input vicp[3][0].y
dcl_input vicp[3][1].y
dcl_output o0.z
dcl_temps 1
mad r0.x, vicp[0][1].y, l(0.100000001), vicp[0][0].y
mad r0.y, vicp[1][1].y, l(0.100000001), vicp[1][0].y
add r0.x, r0.y, r0.x
mad r0.y, vicp[2][1].y, l(0.100000001), vicp[2][0].y
add r0.x, r0.y, r0.x
mul o0.z, r0.x, l(0.333333343)
ret
hs_fork_phase
dcl_input vicp[3][0].z
dcl_input vicp[3][1].z
dcl_output o0.w
dcl_temps 1
mad r0.x, vicp[0][1].z, l(0.100000001), vicp[0][0].z
mad r0.y, vicp[1][1].z, l(0.100000001), vicp[1][0].z
add r0.x, r0.y, r0.x
mad r0.y, vicp[2][1].z, l(0.100000001), vicp[2][0].z
add r0.x, r0.y, r0.x
mul o0.w, r0.x, l(0.333333343)
ret
hs_join_phase
dcl_input vicp[3][0].xyz
dcl_output_siv o0.x, finalTriUeq0EdgeTessFactor
dcl_output_siv o1.x, finalTriVeq0EdgeTessFactor
dcl_output_siv o2.x, finalTriWeq0EdgeTessFactor
dcl_output_siv o3.x, finalTriInsideTessFactor
dcl_temps 2
mov r0.xyz, vicp[0][0].xyz
mov r0.w, l(1)
dp4 r1.x, r0, cb0[0]
dp4 r1.y, r0, cb0[3]
dp4 r0.x, r0, cb0[1]
lt r0.y, r1.x, -r1.y
lt r0.z, r1.y, r1.x
or r0.y, r0.z, r0.y
lt r0.z, r0.x, -r1.y
lt r0.x, r1.y, r0.x
or r0.y, r0.z, r0.y
or r0.x, r0.x, r0.y
mov r1.xyz, vicp[1][0].xyz
mov r1.w, l(1)
dp4 r0.y, r1, cb0[0]
dp4 r0.z, r1, cb0[3]
dp4 r0.w, r1, cb0[1]
lt r1.x, r0.y, -r0.z
lt r0.y, r0.z, r0.y
or r0.y, r0.y, r1.x
lt r1.x, r0.w, -r0.z
lt r0.z, r0.z, r0.w
or r0.y, r0.y, r1.x
or r0.y, r0.z, r0.y
and r0.x, r0.y, r0.x
mov r1.xyz, vicp[2][0].xyz
mov r1.w, l(1)
dp4 r0.y, r1, cb0[0]
dp4 r0.z, r1, cb0[3]
dp4 r0.w, r1, cb0[1]
lt r1.x, r0.y, -r0.z
lt r0.y, r0.z, r0.y
or r0.y, r0.y, r1.x
lt r1.x, r0.w, -r0.z
lt r0.z, r0.z, r0.w
or r0.y, r0.y, r1.x
or r0.y, r0.z, r0.y
and r0.x, r0.y, r0.x
movc r0.x, r0.x, l(0), cb0[4].x
mov o0.x, r0.x
mov o1.x, r0.x
mov o2.x, r0.x
mov o3.x, r0.x
ret
