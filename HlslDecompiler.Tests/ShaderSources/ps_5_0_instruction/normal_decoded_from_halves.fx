Texture2D<uint2> gbuffer;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	float4 o;

	int4 r0;
	float3 r1;
	r0.xy = (int2)sv_position.xy;
	r0.zw = int2(0, 0);
	r0.xy = gbuffer.Load(r0.xyz).xy;
	r0.z = (uint)r0.x >> 16;
	r1.xy = f16tof32(r0.xz);
	r0.x = asint(dot(r1.xy, r1.xy));
	r0.x = asint(-(asfloat(r0.x)) + 1);
	r0.x = asint(max(asfloat(r0.x), 0));
	r1.z = sqrt(asfloat(r0.x));
	o.xyz = r1.xyz * float3(0.5, 0.5, 0.5) + float3(0.5, 0.5, 0.5);
	r0.x = r0.y & 255;
	r0.y = ((uint)r0.y >> 8) & 255;
	r0.xy = asint((float2)(uint2)r0.xy);
	r0.y = asint(-(asfloat(r0.y)) * 0.00392156886 + 1);
	r0.x = asint(asfloat(r0.x) * 0.00392156886);
	o.w = asfloat(r0.y) * asfloat(r0.x);

	return o;
}
