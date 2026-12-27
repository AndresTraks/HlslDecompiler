cbuffer C : register(b0)
{
	float focus;
};

Texture2DMS<float4, 8> scene;
Texture2DMS<float, 8> depth;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	float4 o;

	int4 r0;
	float4 r1;
	float4 r2;
	r0.xy = (int2)sv_position.xy;
	r0.zw = int2(0, 0);
	r1.x = depth.Load(r0.xy, 1).x;
	r1.x = r1.x + -(focus);
	r1.x = -(abs(r1.x)) + 1;
	r1.x = max(r1.x, 0);
	r1.yzw = scene.Load(r0.xy, 1).xyz;
	r1.yzw = r1.xxx * r1.yzw;
	r2.x = depth.Load(r0.xy, 0).x;
	r2.x = r2.x + -(focus);
	r2.x = -(abs(r2.x)) + 1;
	r2.x = max(r2.x, 0);
	r2.yzw = scene.Load(r0.xy, 0).xyz;
	r1.yzw = r2.yzw * r2.xxx + r1.yzw;
	r1.x = r1.x + r2.x;
	r2.x = depth.Load(r0.xy, 2).x;
	r2.x = r2.x + -(focus);
	r2.x = -(abs(r2.x)) + 1;
	r2.x = max(r2.x, 0);
	r2.yzw = scene.Load(r0.xy, 2).xyz;
	r1.yzw = r2.yzw * r2.xxx + r1.yzw;
	r1.x = r1.x + r2.x;
	r2.x = depth.Load(r0.xy, 3).x;
	r2.x = r2.x + -(focus);
	r2.x = -(abs(r2.x)) + 1;
	r2.x = max(r2.x, 0);
	r2.yzw = scene.Load(r0.xy, 3).xyz;
	r1.yzw = r2.yzw * r2.xxx + r1.yzw;
	r1.x = r1.x + r2.x;
	r2.x = depth.Load(r0.xy, 4).x;
	r2.x = r2.x + -(focus);
	r2.x = -(abs(r2.x)) + 1;
	r2.x = max(r2.x, 0);
	r2.yzw = scene.Load(r0.xy, 4).xyz;
	r1.yzw = r2.yzw * r2.xxx + r1.yzw;
	r1.x = r1.x + r2.x;
	r2.x = depth.Load(r0.xy, 5).x;
	r2.x = r2.x + -(focus);
	r2.x = -(abs(r2.x)) + 1;
	r2.x = max(r2.x, 0);
	r2.yzw = scene.Load(r0.xy, 5).xyz;
	r1.yzw = r2.yzw * r2.xxx + r1.yzw;
	r1.x = r1.x + r2.x;
	r2.x = depth.Load(r0.xy, 6).x;
	r2.x = r2.x + -(focus);
	r2.x = -(abs(r2.x)) + 1;
	r2.x = max(r2.x, 0);
	r2.yzw = scene.Load(r0.xy, 6).xyz;
	r1.yzw = r2.yzw * r2.xxx + r1.yzw;
	r1.x = r1.x + r2.x;
	r2.x = depth.Load(r0.xy, 7).x;
	r0.xyz = asint(scene.Load(r0.xy, 7).xyz);
	r0.w = asint(r2.x + -(focus));
	r0.w = asint(-(abs(asfloat(r0.w))) + 1);
	r0.w = asint(max(asfloat(r0.w), 0));
	r0.xyz = asint(asfloat(r0.xyz) * asfloat(r0.www) + r1.yzw);
	r0.w = asint(asfloat(r0.w) + r1.x);
	r0.w = asint(max(asfloat(r0.w), 0.0000999999975));
	o.xyz = asfloat(r0.xyz) / asfloat(r0.www);
	o.w = 1;

	return o;
}
