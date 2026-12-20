float4 lightPos[4] : register(c0);
float4 lightColor[4] : register(c4);
float3 eye : register(c8);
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
	float3 r3;
	float3 r4;
	float3 r5;
	r0.xyz = eye.xyz + -i.texcoord1.xyz;
	r1.xyz = normalize(r0.xyz);
	r0.xyz = lightPos[1].xyz + -i.texcoord1.xyz;
	r2.xyz = normalize(r0.xyz);
	r0.xyz = normalize(i.texcoord.xyz);
	r0.w = dot(-r2.xyz, r0.xyz);
	r0.w = r0.w + r0.w;
	r3 = r0.xyz * -r0.www + -r2.xyz;
	r0.w = saturate(dot(r0.xyz, r2.xyz));
	r2.xyz = r0.www * lightColor[1].xyz;
	r0.w = saturate(dot(r3.xyz, r1.xyz));
	r1.w = pow(r0.w, 16);
	r3 = r1.www * lightColor[1].xyz;
	r4 = lightPos[0].xyz + -i.texcoord1.xyz;
	r5 = normalize(r4.xyz);
	r0.w = dot(-r5.xyz, r0.xyz);
	r0.w = r0.w + r0.w;
	r4 = r0.xyz * -r0.www + -r5.xyz;
	r0.w = saturate(dot(r0.xyz, r5.xyz));
	r2.xyz = lightColor[0].xyz * r0.www + r2.xyz;
	r0.w = saturate(dot(r4.xyz, r1.xyz));
	r1.w = pow(r0.w, 16);
	r3 = lightColor[0].xyz * r1.www + r3.xyz;
	r4 = lightPos[2].xyz + -i.texcoord1.xyz;
	r5 = normalize(r4.xyz);
	r0.w = dot(-r5.xyz, r0.xyz);
	r0.w = r0.w + r0.w;
	r4 = r0.xyz * -r0.www + -r5.xyz;
	r0.w = saturate(dot(r0.xyz, r5.xyz));
	r2.xyz = lightColor[2].xyz * r0.www + r2.xyz;
	r0.w = saturate(dot(r4.xyz, r1.xyz));
	r1.w = pow(r0.w, 16);
	r3 = lightColor[2].xyz * r1.www + r3.xyz;
	r4 = lightPos[3].xyz + -i.texcoord1.xyz;
	r5 = normalize(r4.xyz);
	r0.w = dot(-r5.xyz, r0.xyz);
	r0.w = r0.w + r0.w;
	r4 = r0.xyz * -r0.www + -r5.xyz;
	r0.x = saturate(dot(r0.xyz, r5.xyz));
	r0.xyz = lightColor[3].xyz * r0.xxx + r2.xyz;
	r0.w = saturate(dot(r4.xyz, r1.xyz));
	r1.x = pow(r0.w, 16);
	r1.xyz = lightColor[3].xyz * r1.xxx + r3.xyz;
	r2 = tex2D(tex, i.texcoord2.xy);
	o.xyz = r2.xyz * r0.xyz + r1.xyz;
	o.w = r2.w;

	return o;
}
