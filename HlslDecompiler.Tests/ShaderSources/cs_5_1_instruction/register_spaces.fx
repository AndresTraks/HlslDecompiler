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
	float4 r0;
	int4 r1;
	r0.xy = (float2)(uint2)sv_dispatchthreadid.xy;
	r0.xy = r0.xy + float2(0.5, 0.5);
	r0.xy = r0.xy * float2(0.00390625, 0.00390625);
	r0 = src.SampleLevel(linearClamp, r0.xy, 0);
	r0 = r0 * tint;
	r1.x = (uint)sv_dispatchthreadid.x % (uint)count;
	r1 = asint(weights[r1.x]);
	r0 = r0 * asfloat(r1);
	dst[sv_dispatchthreadid.xy] = r0;
}
