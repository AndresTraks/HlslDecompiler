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
	int2 t0 = (int2)i.sv_position.xy;
	uint2 t1 = stencil.Load(int3(t0, 0)).xy;
	return float4(depth.SampleCmpLevelZero(cmp, i.uv, asfloat(t1.y)).x, (float)(t1.x & 255), asfloat(t1.x >> 8), 1);
}
