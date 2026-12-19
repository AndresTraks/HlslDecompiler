cbuffer P : register(b0)
{
	float2 rcpFrame;
};

SamplerState s;
Texture2D src;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	int4 r0;
	int4 r1;
	int4 r2;
	float4 r3;
	r0.xyz = asint(src.Sample(s, i.texcoord.xy).xyz);
	r1.xy = asint(i.texcoord.xy + -(rcpFrame.xy));
	r1.xyz = asint(src.Sample(s, asfloat(r1.xy)).xyz);
	r0.w = asint(dot(asfloat(r1.xyz), float3(0.298999995, 0.587000012, 0.114000000)));
	r1 = asint(rcpFrame.xyxy * float4(1, -1, -1, 1) + i.texcoord.xyxy);
	r2.xyz = asint(src.Sample(s, asfloat(r1.xy)).xyz);
	r1.x = asint(dot(asfloat(r2.xyz), float3(0.298999995, 0.587000012, 0.114000000)));
	r1.yzw = asint(src.Sample(s, asfloat(r1.zw)).xyz);
	r1.y = asint(dot(asfloat(r1.yzw), float3(0.298999995, 0.587000012, 0.114000000)));
	r1.zw = asint(i.texcoord.xy + rcpFrame.xy);
	r2.xyz = asint(src.Sample(s, asfloat(r1.zw)).xyz);
	r1.z = asint(dot(asfloat(r2.xyz), float3(0.298999995, 0.587000012, 0.114000000)));
	r1.w = asint(dot(asfloat(r0.xyz), float3(0.298999995, 0.587000012, 0.114000000)));
	r2.x = asint(min(asfloat(r0.w), asfloat(r1.x)));
	r2.y = asint(min(asfloat(r1.z), asfloat(r1.y)));
	r2.x = asint(min(asfloat(r2.y), asfloat(r2.x)));
	r2.x = asint(min(asfloat(r1.w), asfloat(r2.x)));
	r2.y = asint(max(asfloat(r0.w), asfloat(r1.x)));
	r2.z = asint(max(asfloat(r1.z), asfloat(r1.y)));
	r2.y = asint(max(asfloat(r2.z), asfloat(r2.y)));
	r1.w = asint(max(asfloat(r1.w), asfloat(r2.y)));
	r2.y = asint(-(asfloat(r2.x)) + asfloat(r1.w));
	r2.z = asint(asfloat(r1.w) * 0.125);
	r2.z = asint(max(asfloat(r2.z), 0.0311999992));
	r2.y = (asfloat(r2.y) < asfloat(r2.z)) ? -1 : 0;
	if (r2.y != 0) {
		o.xyz = asfloat(r0.xyz);
		o.w = 1;
		return o;
	}
	r0.xz = asint(asfloat(r0.ww) + asfloat(r1.xy));
	r0.yw = asint(asfloat(r1.zz) + asfloat(r1.yx));
	r0.y = asint(-(asfloat(r0.y)) + asfloat(r0.x));
	r3.x = asfloat(asint(-(asfloat(r0.y))));
	r3.y = -(asfloat(r0.w)) + asfloat(r0.z);
	r0.x = asint(asfloat(r1.y) + asfloat(r0.x));
	r0.x = asint(asfloat(r1.z) + asfloat(r0.x));
	r0.x = asint(asfloat(r0.x) * 0.03125);
	r0.x = asint(max(asfloat(r0.x), 0.0078125));
	r0.y = asint(min(abs(asfloat(r0.y)), abs(r3.y)));
	r0.x = asint(asfloat(r0.x) + asfloat(r0.y));
	r0.x = asint(1 / asfloat(r0.x));
	r0.xy = asint(asfloat(r0.xx) * r3.xy);
	r0.xy = asint(max(asfloat(r0.xy), float2(-8, -8)));
	r0.xy = asint(min(asfloat(r0.xy), float2(8, 8)));
	r0.xy = asint(asfloat(r0.xy) * rcpFrame.xy);
	r3 = asfloat(r0.xyxy) * float4(-0.166666672, -0.166666672, 0.166666672, 0.166666672) + i.texcoord.xyxy;
	r1.xyz = asint(src.Sample(s, r3.xy).xyz);
	r2.yzw = asint(src.Sample(s, r3.zw).xyz);
	r1.xyz = asint(asfloat(r1.xyz) + asfloat(r2.yzw));
	r2.yzw = asint(asfloat(r1.xyz) * float3(0.5, 0.5, 0.5));
	r0.zw = asint(-(asfloat(r0.xy)) * float2(0.5, 0.5) + i.texcoord.xy);
	r3.xyz = src.Sample(s, asfloat(r0.zw)).xyz;
	r0.xy = asint(asfloat(r0.xy) * float2(0.5, 0.5) + i.texcoord.xy);
	r0.xyz = asint(src.Sample(s, asfloat(r0.xy)).xyz);
	r0.xyz = asint(asfloat(r0.xyz) + r3.xyz);
	r0.xyz = asint(asfloat(r0.xyz) * float3(0.25, 0.25, 0.25));
	r0.xyz = asint(asfloat(r1.xyz) * float3(0.25, 0.25, 0.25) + asfloat(r0.xyz));
	r0.w = asint(dot(asfloat(r0.xyz), float3(0.298999995, 0.587000012, 0.114000000)));
	r1.x = (asfloat(r0.w) < asfloat(r2.x)) ? -1 : 0;
	r0.w = (asfloat(r1.w) < asfloat(r0.w)) ? -1 : 0;
	r0.w = r0.w | r1.x;
	o.xyz = (r0.www != 0) ? asfloat(r2.yzw) : asfloat(r0.xyz);
	o.w = 1;

	return o;
}
