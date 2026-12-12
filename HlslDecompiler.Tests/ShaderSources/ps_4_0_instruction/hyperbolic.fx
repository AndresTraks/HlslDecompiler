float fov;
float exposure;
float fogDensity;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
	float3 color : COLOR;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float3 r1;
	float3 r2;
	r0.xy = i.texcoord.xy * float2(2, 2) + float2(-1, -1);
	r0.zw = r0.xy * float2(1.44269502, 1.44269502);
	r1.xy = exp2(r0.zw);
	r0.zw = exp2(-(r0.zw));
	r0.z = r0.z + r1.x;
	r0.w = -(r0.w) + r1.y;
	r0.z = r0.z * 0.5 + -1;
	r0.z = r0.z * r0.w;
	r0.w = i.texcoord.y * fov;
	r1.x = sin(r0.w);
	r2.x = cos(r0.w);
	r0.w = r1.x / r2.x;
	r0.xy = r0.ww * r0.xy;
	r0.x = r0.y * r0.x;
	o.w = r0.z * 0.5 + r0.x;
	r0.xyz = i.color.xyz * exposure;
	r0.xyz = r0.xyz * float3(1.44269502, 1.44269502, 1.44269502);
	r1 = exp2(r0.xyz);
	r0.xyz = exp2(-(r0.xyz));
	r2 = r0.xyz + r1.xyz;
	r0.xyz = -(r0.xyz) + r1.xyz;
	r1 = float3(1, 1, 1) / r2.xyz;
	r0.xyz = r0.xyz * r1.xyz;
	r0.w = -(i.texcoord1) * fogDensity;
	r0.w = r0.w * 1.44269502;
	r0.w = exp2(r0.w);
	o.xyz = r0.www * r0.xyz;

	return o;
}
