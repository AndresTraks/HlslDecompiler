cbuffer C : register(b0)
{
	uint4 visible[8];
};

Texture2D<uint> ids;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	uint t0 = ids.Load(int3((int2)sv_position.xy, 0));
	uint t1 = (visible[t0 >> 7][(t0 >> 5) & 3] >> t0) & 1;
	return t1 ? 1.0 : float4(0.200000003, 0.200000003, 0.200000003, 1);
}
