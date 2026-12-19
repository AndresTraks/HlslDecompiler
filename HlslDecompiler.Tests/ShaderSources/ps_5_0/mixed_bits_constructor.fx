SamplerComparisonState cmp;
Texture2D<uint2> stencil;
Texture2D<float> depth;

struct PS_IN
{
	noperspective float4 sv_position : SV_Position;
	float2 uv : UV;
};

float4 main(PS_IN i) : SV_Target
{
	int3 t0 = int3((int2)i.sv_position.xy, 0);
	int2 t1 = stencil.Load(t0).xy;
	return float4(depth.SampleCmpLevelZero(cmp, i.uv, asfloat(t1.y)).x, (float)(uint)(t1.x & 255), asfloat((uint)t1.x >> 8), 1);
}
