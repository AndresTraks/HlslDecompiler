int count : register(i0);
float4 lightPos[8];
float4 lightCol[8];
sampler2D albedo;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
	float3 texcoord2 : TEXCOORD2;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	float4 r4;
	float4 r5;
	r0.xyz = normalize(i.texcoord2.xyz);
	r1.xyz = 0;
	r0.w = 0;
	for (int i0 = 0; i0 < count; i0++) {
		r2 = r0.w + float4(-0, -1, -2, -3);
		r3 = r0.w + float4(-4, -5, -6, -7);
		r4.x = 0;
		r5 = (-abs(r2.x) >= 0) ? lightPos[0] : r4.x;
		r5 = (-abs(r2.y) >= 0) ? lightPos[1] : r5;
		r5 = (-abs(r2.z) >= 0) ? lightPos[2] : r5;
		r5 = (-abs(r2.w) >= 0) ? lightPos[3] : r5;
		r5 = (-abs(r3.x) >= 0) ? lightPos[4] : r5;
		r5 = (-abs(r3.y) >= 0) ? lightPos[5] : r5;
		r5 = (-abs(r3.z) >= 0) ? lightPos[6] : r5;
		r5 = (-abs(r3.w) >= 0) ? lightPos[7] : r5;
		r4.yzw = r5.xyz + -i.texcoord1.xyz;
		r1.w = dot(r4.yzw, r4.yzw);
		r5.xyz = (-abs(r2.xxx) >= 0) ? lightCol[0].xyz : r4.xxx;
		r5.xyz = (-abs(r2.yyy) >= 0) ? lightCol[1].xyz : r5.xyz;
		r2.xyz = (-abs(r2.zzz) >= 0) ? lightCol[2].xyz : r5.xyz;
		r2.xyz = (-abs(r2.www) >= 0) ? lightCol[3].xyz : r2.xyz;
		r2.xyz = (-abs(r3.xxx) >= 0) ? lightCol[4].xyz : r2.xyz;
		r2.xyz = (-abs(r3.yyy) >= 0) ? lightCol[5].xyz : r2.xyz;
		r2.xyz = (-abs(r3.zzz) >= 0) ? lightCol[6].xyz : r2.xyz;
		r2.xyz = (-abs(r3.www) >= 0) ? lightCol[7].xyz : r2.xyz;
		r2.w = rsqrt(r1.w);
		r3.xyz = r2.www * r4.yzw;
		r2.w = saturate(dot(r0.xyz, r3.xyz));
		r2.xyz = r2.www * r2.xyz;
		r1.w = r1.w * r5.w + 1;
		r1.w = 1 / r1.w;
		r1.xyz = r2.xyz * r1.www + r1.xyz;
		r0.w = r0.w + 1;
	}
	r0 = tex2D(albedo, i.texcoord.xy);
	o.xyz = r0.xyz * r1.xyz;
	o.w = 1;

	return o;
}
