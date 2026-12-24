SamplerState samplers[2] : register(s3, space1);
Texture2D<float> grid[6] : register(t10);
Texture2D cascades[4] : register(t1, space2);
StructuredBuffer<float4> palettes[3] : register(t0, space4);
RWTexture2D<float4> outputs[2] : register(u2, space1);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 r0;
	int4 r1;
	int4 r2;
	r0.xy = (float2)(uint2)sv_dispatchthreadid.xy;
	r0.xy = r0.xy + float2(0.5, 0.5);
	r0.xy = r0.xy * float2(0.001953125, 0.001953125);
	r1 = asint(cascades[1].SampleLevel(samplers[0], r0.xy, 0));
	r0 = cascades[3].SampleLevel(samplers[1], r0.xy, 1);
	r0 = r0 + asfloat(r1);
	r1.x = sv_dispatchthreadid.x & 15;
	r1 = asint(palettes[2][r1.x]);
	r2.xy = sv_dispatchthreadid.xy;
	r2.zw = int2(0, 0);
	r2.x = asint(grid[5].Load(r2.xyz).x);
	r0 = r0 * asfloat(r1);
	r0 = asfloat(r2.x) * r0;
	outputs[1][sv_dispatchthreadid.xy] = r0;
}
