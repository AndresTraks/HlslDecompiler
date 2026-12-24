cbuffer Frame : register(b0, space1)
{
	float4 tint;
	uint count;
};

SamplerState linearClamp : register(s0, space2);
Texture2D src : register(t0, space2);
StructuredBuffer<float4> weights : register(t2, space3);
RWTexture2D<float4> dst : register(u1, space1);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 t0 = src.SampleLevel(linearClamp, 0.00390625 * ((float2)sv_dispatchthreadid.xy + 0.5), 0);
	float4 t1 = weights[sv_dispatchthreadid.x % count];
	dst[sv_dispatchthreadid.xy] = t0 * tint * t1;
}
