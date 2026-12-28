Texture2D<float> depth;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	float4 o;

	int4 r0;
	int4 r1;
	int4 r2;
	int4 r3;
	r0.zw = int2(0, 0);
	r1.xy = (int2)sv_position.xy;
	r0.xy = r1.xy << 1;
	r1.x = asint(depth.Load(r0.xyz));
	r1.yzw = asint(float3(0, 0, 1));
	r0.z = asint(min(asfloat(r1.x), 1));
	r1 = r0.xyxy + int4(0, 1, 1, 0);
	r2.xy = r0.xy + int2(1, 1);
	r3.xy = r1.zw;
	r3.zw = int2(0, 0);
	r3.x = asint(depth.Load(r3.xyz));
	r3.yzw = asint(float3(0, 0, 1));
	r0.x = asint(min(asfloat(r0.z), asfloat(r3.x)));
	r1.zw = int2(0, 0);
	r1.x = asint(depth.Load(r1.xyz));
	r1.yzw = asint(float3(0, 0, 1));
	r0.x = asint(min(asfloat(r0.x), asfloat(r1.x)));
	r2.zw = int2(0, 0);
	r1.x = asint(depth.Load(r2.xyz));
	r1.yzw = asint(float3(0, 0, 1));
	o = min(asfloat(r0.x), asfloat(r1.x));

	return o;
}
