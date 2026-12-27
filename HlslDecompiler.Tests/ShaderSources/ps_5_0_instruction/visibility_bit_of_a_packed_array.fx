cbuffer C : register(b0)
{
	uint4 visible[8];
};

Texture2D<uint> ids;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	float4 o;

	int4 r0;
	int4 r1;
	int4 r2;
	r0.xy = (int2)sv_position.xy;
	r0.zw = int2(0, 0);
	r0.x = ids.Load(r0.xyz).x;
	r0.y = (uint)r0.x >> 7;
	r0.z = ((uint)r0.x >> 5) & 3;
	r0.w = -r0.z;
	r1.xyz = ((uint3)r0.zzz < uint3(1, 2, 3)) ? -1 : 0;
	r0.z = r0.z + -3;
	r2.z = (r1.y != 0) ? 0 : r0.z;
	r2.y = r0.w & r1.y;
	r2.w = (r1.z == 0) ? -1 : 0;
	r2.x = r1.x;
	r1 = r2 & visible[r0.y];
	r0.yz = r1.yw | r1.xz;
	r0.y = r0.z | r0.y;
	r0.x = (uint)r0.y >> r0.x;
	r0.x = r0.x & 1;
	o = (r0.x != 0) ? float4(1, 1, 1, 1) : float4(0.200000003, 0.200000003, 0.200000003, 1);

	return o;
}
