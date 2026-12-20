float4 lightPos[4] : register(c0);
float4 lightColor[4] : register(c4);
float3 ambient : register(c8);
sampler2D tex : register(s0);

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
	float2 texcoord2 : TEXCOORD2;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0.xyz = lightPos[0].xyz + -i.texcoord1.xyz;
	r0.w = dot(r0.xyz, r0.xyz);
	r1.x = rsqrt(r0.w);
	r1.w = lightPos[0].w;
	r0.w = saturate(r0.w * -r1.w + 1);
	r0.xyz = r0.xyz * r1.xxx;
	r0.x = saturate(dot(i.texcoord.xyz, r0.xyz));
	r0.xyz = r0.xxx * lightColor[0].xyz;
	r0.xyz = r0.xyz * r0.www + ambient.xyz;
	r1.xyz = lightPos[1].xyz + -i.texcoord1.xyz;
	r0.w = dot(r1.xyz, r1.xyz);
	r1.w = rsqrt(r0.w);
	r2.w = lightPos[1].w;
	r0.w = saturate(r0.w * -r2.w + 1);
	r1.xyz = r1.www * r1.xyz;
	r1.x = saturate(dot(i.texcoord.xyz, r1.xyz));
	r1.xyz = r1.xxx * lightColor[1].xyz;
	r0.xyz = r1.xyz * r0.www + r0.xyz;
	r1.xyz = lightPos[2].xyz + -i.texcoord1.xyz;
	r0.w = dot(r1.xyz, r1.xyz);
	r1.w = rsqrt(r0.w);
	r2.w = lightPos[2].w;
	r0.w = saturate(r0.w * -r2.w + 1);
	r1.xyz = r1.www * r1.xyz;
	r1.x = saturate(dot(i.texcoord.xyz, r1.xyz));
	r1.xyz = r1.xxx * lightColor[2].xyz;
	r0.xyz = r1.xyz * r0.www + r0.xyz;
	r1.xyz = lightPos[3].xyz + -i.texcoord1.xyz;
	r0.w = dot(r1.xyz, r1.xyz);
	r1.w = rsqrt(r0.w);
	r2.w = lightPos[3].w;
	r0.w = saturate(r0.w * -r2.w + 1);
	r1.xyz = r1.www * r1.xyz;
	r1.x = saturate(dot(i.texcoord.xyz, r1.xyz));
	r1.xyz = r1.xxx * lightColor[3].xyz;
	r0.xyz = r1.xyz * r0.www + r0.xyz;
	r1 = tex2D(tex, i.texcoord2.xy);
	o.xyz = r0.xyz * r1.xyz;
	o.w = r1.w;

	return o;
}
