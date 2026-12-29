cbuffer cb : register(b0)
{
	float4x4 proj;
	float2 frames;
	float lifetime;
};

struct GS_IN
{
	float3 position : POSITION;
	float age : AGE;
	float spin : SPIN;
};

struct GS_OUT
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
};

[maxvertexcount(4)]
void main(point GS_IN i[1], inout TriangleStream<GS_OUT> stream)
{
	GS_OUT o;

	int4 r0;
	float4 r1;
	float3 r2;
	float4 r3;
	float4 r4;
	r0.x = asint(saturate(i[0].age / lifetime));
	r0.y = (asfloat(r0.x) >= 1) ? -1 : 0;
	if (r0.y != 0) {
		return;
	}
	r0.y = asint(asfloat(r0.x) * 0.899999976 + 0.100000001);
	r0.z = asint(i[0].age * i[0].spin);
	r1.x = sin(asfloat(r0.z));
	r2.x = cos(asfloat(r0.z));
	r0.z = asint(asfloat(r0.x) * frames.x);
	r0.z = asint(asfloat(r0.z) * frames.y);
	r0.z = asint(floor(asfloat(r0.z)));
	r0.z = asint(asfloat(r0.z) / frames.x);
	r0.w = (asfloat(r0.z) >= -(asfloat(r0.z))) ? -1 : 0;
	r1.y = frac(abs(asfloat(r0.z)));
	r0.w = asint((r0.w != 0) ? r1.y : -(r1.y));
	r3.x = asfloat(r0.w) * frames.x;
	r3.y = floor(asfloat(r0.z));
	r0.zw = asint(r3.xy / frames.xy);
	r3.y = -(r1.x) + -(r2.x);
	r3.z = -(r1.x) + r2.x;
	r4.xy = asfloat(r0.yy) * r3.yz;
	r4.zw = float2(0, 1);
	r4.xyz = r4.xyz + i[0].position.xyz;
	r1.y = dot(r4, transpose(proj)[0]);
	r1.z = dot(r4, transpose(proj)[1]);
	r1.w = dot(r4, transpose(proj)[2]);
	r2.y = dot(r4, transpose(proj)[3]);
	r0.x = asint(-(asfloat(r0.x)) + 1);
	o.sv_position.x = r1.y;
	o.sv_position.y = r1.z;
	o.sv_position.z = r1.w;
	o.sv_position.w = r2.y;
	o.texcoord = asfloat(r0.zw);
	o.texcoord1 = asfloat(r0.x);
	stream.Append(o);
	r3.w = r1.x + r2.x;
	r4.xy = asfloat(r0.yy) * r3.zw;
	r4.zw = float2(0, 1);
	r4.xyz = r4.xyz + i[0].position.xyz;
	r1.y = dot(r4, transpose(proj)[0]);
	r1.z = dot(r4, transpose(proj)[1]);
	r1.w = dot(r4, transpose(proj)[2]);
	r2.y = dot(r4, transpose(proj)[3]);
	r4 = float4(1, 0, 0, 1) / frames.xyxy;
	r4 = asfloat(r0.zwzw) + r4;
	o.sv_position.x = r1.y;
	o.sv_position.y = r1.z;
	o.sv_position.z = r1.w;
	o.sv_position.w = r2.y;
	o.texcoord = r4.xy;
	o.texcoord1 = asfloat(r0.x);
	stream.Append(o);
	r3.x = r1.x + -(r2.x);
	r1.xy = asfloat(r0.yy) * r3.xy;
	r1.zw = float2(0, 1);
	r1.xyz = r1.xyz + i[0].position.xyz;
	r2.x = dot(r1, transpose(proj)[0]);
	r2.y = dot(r1, transpose(proj)[1]);
	r2.z = dot(r1, transpose(proj)[2]);
	r1.x = dot(r1, transpose(proj)[3]);
	o.sv_position.x = r2.x;
	o.sv_position.y = r2.y;
	o.sv_position.z = r2.z;
	o.sv_position.w = r1.x;
	o.texcoord = r4.zw;
	o.texcoord1 = asfloat(r0.x);
	stream.Append(o);
	r1.xy = asfloat(r0.yy) * r3.wx;
	r1.zw = float2(0, 1);
	r1.xyz = r1.xyz + i[0].position.xyz;
	r0.y = asint(dot(r1, transpose(proj)[0]));
	r2.x = dot(r1, transpose(proj)[1]);
	r2.y = dot(r1, transpose(proj)[2]);
	r1.x = dot(r1, transpose(proj)[3]);
	r1.yz = float2(1, 1) / frames.xy;
	r0.zw = asint(asfloat(r0.zw) + r1.yz);
	o.sv_position.x = asfloat(r0.y);
	o.sv_position.y = r2.x;
	o.sv_position.z = r2.y;
	o.sv_position.w = r1.x;
	o.texcoord = asfloat(r0.zw);
	o.texcoord1 = asfloat(r0.x);
	stream.Append(o);
}
