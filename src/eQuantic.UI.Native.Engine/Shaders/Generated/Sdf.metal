#include <metal_stdlib>
#include <metal_math>
#include <metal_texture>
using namespace metal;

#line 90 "core"
struct vertexOutput_0
{
    float4 output_0 [[position]];
};


#line 8 "Sdf.slang"
struct DrawUniforms_0
{
    float4 inv0_0;
    float4 inv1_0;
    float4 rect_0;
    float4 radii_0;
    float4 colorA_0;
    float4 colorB_0;
    float4 gradient_0;
    float4 flags_0;
    float4 clipRect_0;
    float4 clipRadii_0;
};


#line 1084 "core"
struct KernelContext_0
{
    DrawUniforms_0 constant* u_0;
    texture2d<float, access::sample> coverageTexture_0;
    texture2d<float, access::sample> colorTexture_0;
    sampler textureSampler_0;
};


#line 98 "Sdf.slang"
[[vertex]] vertexOutput_0 fullscreen_vertex(uint vid_0 [[vertex_id]], DrawUniforms_0 constant* u_1 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_1 [[texture(0)]], texture2d<float, access::sample> colorTexture_1 [[texture(1)]], sampler textureSampler_1 [[sampler(0)]])
{

#line 98
    thread KernelContext_0 kernelContext_0;

#line 98
    (&kernelContext_0)->u_0 = u_1;

#line 98
    (&kernelContext_0)->coverageTexture_0 = coverageTexture_1;

#line 98
    (&kernelContext_0)->colorTexture_0 = colorTexture_1;

#line 98
    (&kernelContext_0)->textureSampler_0 = textureSampler_1;


    array<float2, int(3)> positions_0 = { float2(-1.0f, -1.0f), float2(3.0f, -1.0f), float2(-1.0f, 3.0f) };

#line 101
    vertexOutput_0 _S1 = { float4(positions_0[vid_0], 0.0f, 1.0f) };
    return _S1;
}


#line 60
float sdAnnularSector_0(float2 p_0, float innerRadius_0, float outerRadius_0, float startAngle_0, float endAngle_0, float rounding_0)
{

    float rIn_0 = innerRadius_0 + rounding_0;
    float rOut_0 = outerRadius_0 - rounding_0;
    float mid_0 = (startAngle_0 + endAngle_0) / 2.0f;
    float half_0 = (endAngle_0 - startAngle_0) / 2.0f;

    float cosMid_0 = cos(mid_0);
    float sinMid_0 = sin(mid_0);
    float _S2 = p_0.x;

#line 70
    float _S3 = p_0.y;

#line 70
    float qx_0 = cosMid_0 * _S2 + sinMid_0 * _S3;
    float qy_0 = abs(- sinMid_0 * _S2 + cosMid_0 * _S3);
    float r_0 = sqrt(qx_0 * qx_0 + qy_0 * qy_0);

    float sinHalf_0 = sin(half_0);
    float cosHalf_0 = cos(half_0);
    float w_0 = qx_0 * sinHalf_0 - qy_0 * cosHalf_0;

#line 76
    float d_0;


    if(w_0 >= rounding_0)
    {

#line 79
        d_0 = max(max(rIn_0 - r_0, r_0 - rOut_0), rounding_0 - w_0);

#line 79
    }
    else
    {

#line 86
        float _S4 = rounding_0 * rounding_0;

#line 85
        float s_0 = clamp(qx_0 * cosHalf_0 + qy_0 * sinHalf_0, sqrt(max(rIn_0 * rIn_0 - _S4, 0.0f)), sqrt(max(rOut_0 * rOut_0 - _S4, 0.0f)));

#line 90
        float dx_0 = qx_0 - (s_0 * cosHalf_0 + rounding_0 * sinHalf_0);
        float dy_0 = qy_0 - (s_0 * sinHalf_0 - rounding_0 * cosHalf_0);

#line 91
        d_0 = sqrt(dx_0 * dx_0 + dy_0 * dy_0);

#line 79
    }

#line 94
    return d_0 - rounding_0;
}


#line 44
float sdRoundedRect_0(float2 p_1, float2 halfSize_0, float4 radii_1)
{

#line 44
    float r_1;


    if((p_1.x) >= 0.0f)
    {

#line 47
        if((p_1.y) >= 0.0f)
        {

#line 47
            r_1 = radii_1.z;

#line 47
        }
        else
        {

#line 47
            r_1 = radii_1.y;

#line 47
        }

#line 47
    }
    else
    {

#line 48
        if((p_1.y) >= 0.0f)
        {

#line 48
            r_1 = radii_1.w;

#line 48
        }
        else
        {

#line 48
            r_1 = radii_1.x;

#line 48
        }

#line 47
    }

    float2 q_0 = abs(p_1) - (halfSize_0 - float2(r_1) );


    return length(max(q_0, float2(0.0f) )) + min(max(q_0.x, q_0.y), 0.0f) - r_1;
}


#line 38
float srgbToLinear_0(float c_0)
{

#line 38
    float _S5;

    if(c_0 <= 0.04044999927282333f)
    {

#line 40
        _S5 = c_0 / 12.92000007629394531f;

#line 40
    }
    else
    {

#line 40
        _S5 = pow((c_0 + 0.05499999970197678f) / 1.0549999475479126f, 2.40000009536743164f);

#line 40
    }

#line 40
    return _S5;
}


#line 40
struct pixelOutput_0
{
    float4 output_1 [[color(0)]];
};


#line 106
[[fragment]] pixelOutput_0 sdf_fragment(float4 position_0 [[position]], DrawUniforms_0 constant* u_2 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_2 [[texture(0)]], texture2d<float, access::sample> colorTexture_2 [[texture(1)]], sampler textureSampler_2 [[sampler(0)]])
{

#line 106
    thread KernelContext_0 kernelContext_1;

#line 106
    (&kernelContext_1)->u_0 = u_2;

#line 106
    (&kernelContext_1)->coverageTexture_0 = coverageTexture_2;

#line 106
    (&kernelContext_1)->colorTexture_0 = colorTexture_2;

#line 106
    (&kernelContext_1)->textureSampler_0 = textureSampler_2;


    float2 pixel_0 = position_0.xy;

    float _S6 = pixel_0.x;

#line 111
    float _S7 = pixel_0.y;

#line 111
    float _S8 = _S6 * u_2->inv0_0.x + _S7 * u_2->inv0_0.y + u_2->inv0_0.z;
    float _S9 = _S6 * u_2->inv1_0.x + _S7 * u_2->inv1_0.y + u_2->inv1_0.z;

#line 110
    float2 local_0 = float2(_S8, _S9);

#line 110
    bool _S10;

#line 116
    if((u_2->flags_0.x) > 2.5f)
    {

#line 116
        _S10 = (u_2->flags_0.x) < 3.5f;

#line 116
    }
    else
    {

#line 116
        _S10 = false;

#line 116
    }

#line 116
    float d_1;

#line 116
    if(_S10)
    {

#line 116
        d_1 = sdAnnularSector_0(local_0 - (&kernelContext_1)->u_0->rect_0.xy, (&kernelContext_1)->u_0->radii_0.x, (&kernelContext_1)->u_0->rect_0.z, (&kernelContext_1)->u_0->radii_0.y, (&kernelContext_1)->u_0->radii_0.z, (&kernelContext_1)->u_0->radii_0.w);

#line 116
    }
    else
    {



        float d_2 = sdRoundedRect_0(local_0 - (&kernelContext_1)->u_0->rect_0.xy, (&kernelContext_1)->u_0->rect_0.zw, (&kernelContext_1)->u_0->radii_0);
        if((u_2->flags_0.x) > 0.5f)
        {

#line 123
            _S10 = (u_2->flags_0.x) < 1.5f;

#line 123
        }
        else
        {

#line 123
            _S10 = false;

#line 123
        }

#line 123
        if(_S10)
        {

#line 123
            d_1 = abs(d_2) - u_2->inv1_0.w / 2.0f;

#line 123
        }
        else
        {

#line 123
            d_1 = d_2;

#line 123
        }

#line 116
    }

#line 128
    if((u_2->flags_0.x) > 1.5f)
    {

#line 128
        _S10 = (u_2->flags_0.x) < 2.5f;

#line 128
    }
    else
    {

#line 128
        _S10 = false;

#line 128
    }

#line 128
    float coverage_0;

#line 128
    if(_S10)
    {

        float sigma_0 = u_2->inv1_0.w * u_2->inv0_0.w / 2.0f;
        if(sigma_0 <= 0.0f)
        {

#line 132
            coverage_0 = clamp(0.5f - d_1 * u_2->inv0_0.w, 0.0f, 1.0f);

#line 132
        }
        else
        {



            float t_0 = clamp((d_1 * u_2->inv0_0.w + 1.5f * sigma_0) / (3.0f * sigma_0), 0.0f, 1.0f);

#line 138
            coverage_0 = 1.0f - t_0 * t_0 * (3.0f - 2.0f * t_0);

#line 132
        }

#line 128
    }
    else
    {

#line 128
        coverage_0 = clamp(0.5f - d_1 * u_2->inv0_0.w, 0.0f, 1.0f);

#line 128
    }

#line 146
    if(coverage_0 <= 0.0f)
    {

#line 146
        discard_fragment();

#line 146
    }



    if((u_2->flags_0.z) > 0.5f)
    {

        float coverage_1 = coverage_0 * clamp(0.5f - sdRoundedRect_0(pixel_0 - (&kernelContext_1)->u_0->clipRect_0.xy, (&kernelContext_1)->u_0->clipRect_0.zw, (&kernelContext_1)->u_0->clipRadii_0), 0.0f, 1.0f);
        if(coverage_1 <= 0.0f)
        {

#line 154
            discard_fragment();

#line 154
        }

#line 154
        coverage_0 = coverage_1;

#line 150
    }

#line 159
    float4 _S11 = (&kernelContext_1)->u_0->colorA_0;

#line 159
    float dx_1;

#line 159
    float4 srgb_0;
    if((u_2->flags_0.y) > 1.5f)
    {

        if(((&kernelContext_1)->u_0->gradient_0.z) <= 0.0f)
        {

#line 163
            dx_1 = 0.0f;

#line 163
        }
        else
        {

#line 163
            dx_1 = (_S8 - (&kernelContext_1)->u_0->gradient_0.x) / (&kernelContext_1)->u_0->gradient_0.z;

#line 163
        }

#line 163
        float dy_1;
        if(((&kernelContext_1)->u_0->gradient_0.w) <= 0.0f)
        {

#line 164
            dy_1 = 0.0f;

#line 164
        }
        else
        {

#line 164
            dy_1 = (_S9 - (&kernelContext_1)->u_0->gradient_0.y) / (&kernelContext_1)->u_0->gradient_0.w;

#line 164
        }

#line 164
        srgb_0 = mix((&kernelContext_1)->u_0->colorA_0, (&kernelContext_1)->u_0->colorB_0, float4(clamp(sqrt(dx_1 * dx_1 + dy_1 * dy_1), 0.0f, 1.0f)) );

#line 160
    }
    else
    {

#line 168
        if((u_2->flags_0.y) > 0.5f)
        {
            float2 axis_0 = (&kernelContext_1)->u_0->gradient_0.zw - (&kernelContext_1)->u_0->gradient_0.xy;
            float len2_0 = dot(axis_0, axis_0);
            if(len2_0 <= 0.0f)
            {

#line 172
                dx_1 = 0.0f;

#line 172
            }
            else
            {

#line 172
                dx_1 = clamp(dot(local_0 - (&kernelContext_1)->u_0->gradient_0.xy, axis_0) / len2_0, 0.0f, 1.0f);

#line 172
            }

#line 172
            srgb_0 = mix((&kernelContext_1)->u_0->colorA_0, (&kernelContext_1)->u_0->colorB_0, float4(dx_1) );

#line 168
        }
        else
        {

#line 168
            srgb_0 = _S11;

#line 168
        }

#line 160
    }

#line 177
    float a_0 = srgb_0.w * coverage_0;

#line 177
    pixelOutput_0 _S12 = { float4(float3(srgbToLinear_0(srgb_0.x), srgbToLinear_0(srgb_0.y), srgbToLinear_0(srgb_0.z)) * float3(a_0) , a_0) };

    return _S12;
}


#line 179
struct pixelOutput_1
{
    float4 output_2 [[color(0)]];
};



[[fragment]] pixelOutput_1 textured_fragment(float4 position_1 [[position]], DrawUniforms_0 constant* u_3 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_3 [[texture(0)]], texture2d<float, access::sample> colorTexture_3 [[texture(1)]], sampler textureSampler_3 [[sampler(0)]])
{

#line 186
    thread KernelContext_0 kernelContext_2;

#line 186
    (&kernelContext_2)->u_0 = u_3;

#line 186
    (&kernelContext_2)->coverageTexture_0 = coverageTexture_3;

#line 186
    (&kernelContext_2)->colorTexture_0 = colorTexture_3;

#line 186
    (&kernelContext_2)->textureSampler_0 = textureSampler_3;

    float2 pixel_1 = position_1.xy;

    float _S13 = pixel_1.x;

#line 190
    float _S14 = pixel_1.y;

#line 190
    float _S15 = _S13 * u_3->inv0_0.x + _S14 * u_3->inv0_0.y + u_3->inv0_0.z;
    float _S16 = _S13 * u_3->inv1_0.x + _S14 * u_3->inv1_0.y + u_3->inv1_0.z;

#line 189
    float2 local_1 = float2(_S15, _S16);

#line 195
    float2 uv_0 = (local_1 - (u_3->rect_0.xy - u_3->rect_0.zw)) / (u_3->rect_0.zw * float2(2.0f) );
    float _S17 = uv_0.x;

#line 196
    bool _S18;

#line 196
    if(_S17 < 0.0f)
    {

#line 196
        _S18 = true;

#line 196
    }
    else
    {

#line 196
        _S18 = _S17 >= 1.0f;

#line 196
    }

#line 196
    if(_S18)
    {

#line 196
        _S18 = true;

#line 196
    }
    else
    {

#line 196
        _S18 = (uv_0.y) < 0.0f;

#line 196
    }

#line 196
    if(_S18)
    {

#line 196
        _S18 = true;

#line 196
    }
    else
    {

#line 196
        _S18 = (uv_0.y) >= 1.0f;

#line 196
    }

#line 196
    if(_S18)
    {

#line 196
        discard_fragment();

#line 196
    }



    int3 _S19 = int3(min(int((&kernelContext_2)->u_0->gradient_0.x) - int(1), int(_S17 * (&kernelContext_2)->u_0->gradient_0.x)), min(int((&kernelContext_2)->u_0->gradient_0.y) - int(1), int(uv_0.y * (&kernelContext_2)->u_0->gradient_0.y)), int(0));

#line 200
    float coverage_2 = (((&kernelContext_2)->coverageTexture_0).read(vec<uint,2>(((_S19)).xy), uint(((_S19)).z)).x);
    if(coverage_2 <= 0.0f)
    {

#line 201
        discard_fragment();

#line 201
    }

#line 201
    float coverage_3;

    if(((&kernelContext_2)->u_0->flags_0.z) > 0.5f)
    {

        float coverage_4 = coverage_2 * clamp(0.5f - sdRoundedRect_0(pixel_1 - (&kernelContext_2)->u_0->clipRect_0.xy, (&kernelContext_2)->u_0->clipRect_0.zw, (&kernelContext_2)->u_0->clipRadii_0), 0.0f, 1.0f);
        if(coverage_4 <= 0.0f)
        {

#line 207
            discard_fragment();

#line 207
        }

#line 207
        coverage_3 = coverage_4;

#line 203
    }
    else
    {

#line 203
        coverage_3 = coverage_2;

#line 203
    }

#line 215
    float4 _S20 = (&kernelContext_2)->u_0->colorA_0;

#line 215
    float dx_2;

#line 215
    float4 srgb_1;
    if(((&kernelContext_2)->u_0->flags_0.y) > 1.5f)
    {

        if(((&kernelContext_2)->u_0->radii_0.z) <= 0.0f)
        {

#line 219
            dx_2 = 0.0f;

#line 219
        }
        else
        {

#line 219
            dx_2 = (_S15 - (&kernelContext_2)->u_0->radii_0.x) / (&kernelContext_2)->u_0->radii_0.z;

#line 219
        }

#line 219
        float dy_2;
        if(((&kernelContext_2)->u_0->radii_0.w) <= 0.0f)
        {

#line 220
            dy_2 = 0.0f;

#line 220
        }
        else
        {

#line 220
            dy_2 = (_S16 - (&kernelContext_2)->u_0->radii_0.y) / (&kernelContext_2)->u_0->radii_0.w;

#line 220
        }

#line 220
        srgb_1 = mix((&kernelContext_2)->u_0->colorA_0, (&kernelContext_2)->u_0->colorB_0, float4(clamp(sqrt(dx_2 * dx_2 + dy_2 * dy_2), 0.0f, 1.0f)) );

#line 216
    }
    else
    {

#line 224
        if(((&kernelContext_2)->u_0->flags_0.y) > 0.5f)
        {
            float2 axis_1 = (&kernelContext_2)->u_0->radii_0.zw - (&kernelContext_2)->u_0->radii_0.xy;
            float len2_1 = dot(axis_1, axis_1);
            if(len2_1 <= 0.0f)
            {

#line 228
                dx_2 = 0.0f;

#line 228
            }
            else
            {

#line 228
                dx_2 = clamp(dot(local_1 - (&kernelContext_2)->u_0->radii_0.xy, axis_1) / len2_1, 0.0f, 1.0f);

#line 228
            }

#line 228
            srgb_1 = mix((&kernelContext_2)->u_0->colorA_0, (&kernelContext_2)->u_0->colorB_0, float4(dx_2) );

#line 224
        }
        else
        {

#line 224
            srgb_1 = _S20;

#line 224
        }

#line 216
    }

#line 232
    float a_1 = srgb_1.w * coverage_3;

#line 232
    pixelOutput_1 _S21 = { float4(float3(srgbToLinear_0(srgb_1.x), srgbToLinear_0(srgb_1.y), srgbToLinear_0(srgb_1.z)) * float3(a_1) , a_1) };

    return _S21;
}


#line 234
struct pixelOutput_2
{
    float4 output_3 [[color(0)]];
};


#line 244
[[fragment]] pixelOutput_2 blur_down(float4 position_2 [[position]], DrawUniforms_0 constant* u_4 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_4 [[texture(0)]], texture2d<float, access::sample> colorTexture_4 [[texture(1)]], sampler textureSampler_4 [[sampler(0)]])
{

#line 244
    thread KernelContext_0 kernelContext_3;

#line 244
    (&kernelContext_3)->u_0 = u_4;

#line 244
    (&kernelContext_3)->coverageTexture_0 = coverageTexture_4;

#line 244
    (&kernelContext_3)->colorTexture_0 = colorTexture_4;

#line 244
    (&kernelContext_3)->textureSampler_0 = textureSampler_4;

    float2 uv_1 = position_2.xy / (u_4->rect_0.zw * float2(2.0f) );
    float2 half_1 = u_4->gradient_0.xy;

#line 252
    float2 _S22 = float2(half_1.x, - half_1.y);

#line 252
    pixelOutput_2 _S23 = { (((colorTexture_4).sample((textureSampler_4), (uv_1))) * float4(4.0f)  + ((colorTexture_4).sample((textureSampler_4), (uv_1 - half_1))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 + half_1))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 + _S22))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 - _S22)))) / float4(8.0f)  };

    return _S23;
}


#line 254
struct pixelOutput_3
{
    float4 output_4 [[color(0)]];
};


#line 258
[[fragment]] pixelOutput_3 blur_up(float4 position_3 [[position]], DrawUniforms_0 constant* u_5 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_5 [[texture(0)]], texture2d<float, access::sample> colorTexture_5 [[texture(1)]], sampler textureSampler_5 [[sampler(0)]])
{

#line 258
    thread KernelContext_0 kernelContext_4;

#line 258
    (&kernelContext_4)->u_0 = u_5;

#line 258
    (&kernelContext_4)->coverageTexture_0 = coverageTexture_5;

#line 258
    (&kernelContext_4)->colorTexture_0 = colorTexture_5;

#line 258
    (&kernelContext_4)->textureSampler_0 = textureSampler_5;

    float2 uv_2 = position_3.xy / (u_5->rect_0.zw * float2(2.0f) );
    float2 half_2 = u_5->gradient_0.xy;

    float _S24 = half_2.x;

#line 263
    float _S25 = - _S24;
    float _S26 = half_2.y;

#line 264
    float4 _S27 = float4(2.0f) ;



    float _S28 = - _S26;

#line 268
    pixelOutput_3 _S29 = { (((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S25 * 2.0f, 0.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S25, _S26)))) * _S27 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(0.0f, _S26 * 2.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S24, _S26)))) * _S27 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S24 * 2.0f, 0.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S24, _S28)))) * _S27 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(0.0f, _S28 * 2.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S25, _S28)))) * _S27) / float4(12.0f)  };


    return _S29;
}


#line 271
struct pixelOutput_4
{
    float4 output_5 [[color(0)]];
};


#line 281
[[fragment]] pixelOutput_4 layer_composite(float4 position_4 [[position]], DrawUniforms_0 constant* u_6 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_6 [[texture(0)]], texture2d<float, access::sample> colorTexture_6 [[texture(1)]], sampler textureSampler_6 [[sampler(0)]])
{

#line 281
    thread KernelContext_0 kernelContext_5;

#line 281
    (&kernelContext_5)->u_0 = u_6;

#line 281
    (&kernelContext_5)->coverageTexture_0 = coverageTexture_6;

#line 281
    (&kernelContext_5)->colorTexture_0 = colorTexture_6;

#line 281
    (&kernelContext_5)->textureSampler_0 = textureSampler_6;

    float2 pixel_2 = position_4.xy;

    float _S30 = pixel_2.x;

#line 285
    float _S31 = pixel_2.y;



    float2 uv_3 = (float2(_S30 * u_6->inv0_0.x + _S31 * u_6->inv0_0.y + u_6->inv0_0.z, _S30 * u_6->inv1_0.x + _S31 * u_6->inv1_0.y + u_6->inv1_0.z) - (u_6->rect_0.xy - u_6->rect_0.zw)) / (u_6->rect_0.zw * float2(2.0f) );
    float _S32 = uv_3.x;

#line 290
    bool _S33;

#line 290
    if(_S32 < 0.0f)
    {

#line 290
        _S33 = true;

#line 290
    }
    else
    {

#line 290
        _S33 = _S32 >= 1.0f;

#line 290
    }

#line 290
    if(_S33)
    {

#line 290
        _S33 = true;

#line 290
    }
    else
    {

#line 290
        _S33 = (uv_3.y) < 0.0f;

#line 290
    }

#line 290
    if(_S33)
    {

#line 290
        _S33 = true;

#line 290
    }
    else
    {

#line 290
        _S33 = (uv_3.y) >= 1.0f;

#line 290
    }

#line 290
    if(_S33)
    {

#line 290
        discard_fragment();

#line 290
    }



    int3 _S34 = int3(min(int((&kernelContext_5)->u_0->gradient_0.x) - int(1), int(_S32 * (&kernelContext_5)->u_0->gradient_0.x)), min(int((&kernelContext_5)->u_0->gradient_0.y) - int(1), int(uv_3.y * (&kernelContext_5)->u_0->gradient_0.y)), int(0));

#line 294
    float4 texel_0 = (((&kernelContext_5)->colorTexture_0).read(vec<uint,2>(((_S34)).xy), uint(((_S34)).z)));

    float alpha_0 = (&kernelContext_5)->u_0->colorA_0.w;

#line 296
    float alpha_1;
    if(((&kernelContext_5)->u_0->flags_0.z) > 0.5f)
    {

#line 297
        alpha_1 = alpha_0 * clamp(0.5f - sdRoundedRect_0(pixel_2 - (&kernelContext_5)->u_0->clipRect_0.xy, (&kernelContext_5)->u_0->clipRect_0.zw, (&kernelContext_5)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 297
    }
    else
    {

#line 297
        alpha_1 = alpha_0;

#line 297
    }

#line 302
    if(alpha_1 <= 0.0f)
    {

#line 302
        discard_fragment();

#line 302
    }

#line 302
    pixelOutput_4 _S35 = { texel_0 * float4(alpha_1)  };

    return _S35;
}


#line 304
struct pixelOutput_5
{
    float4 output_6 [[color(0)]];
};



[[fragment]] pixelOutput_5 textured_rgba_fragment(float4 position_5 [[position]], DrawUniforms_0 constant* u_7 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_7 [[texture(0)]], texture2d<float, access::sample> colorTexture_7 [[texture(1)]], sampler textureSampler_7 [[sampler(0)]])
{

#line 311
    thread KernelContext_0 kernelContext_6;

#line 311
    (&kernelContext_6)->u_0 = u_7;

#line 311
    (&kernelContext_6)->coverageTexture_0 = coverageTexture_7;

#line 311
    (&kernelContext_6)->colorTexture_0 = colorTexture_7;

#line 311
    (&kernelContext_6)->textureSampler_0 = textureSampler_7;

    float2 pixel_3 = position_5.xy;

    float _S36 = pixel_3.x;

#line 315
    float _S37 = pixel_3.y;



    float2 uv_4 = (float2(_S36 * u_7->inv0_0.x + _S37 * u_7->inv0_0.y + u_7->inv0_0.z, _S36 * u_7->inv1_0.x + _S37 * u_7->inv1_0.y + u_7->inv1_0.z) - (u_7->rect_0.xy - u_7->rect_0.zw)) / (u_7->rect_0.zw * float2(2.0f) );
    float _S38 = uv_4.x;

#line 320
    bool _S39;

#line 320
    if(_S38 < 0.0f)
    {

#line 320
        _S39 = true;

#line 320
    }
    else
    {

#line 320
        _S39 = _S38 >= 1.0f;

#line 320
    }

#line 320
    if(_S39)
    {

#line 320
        _S39 = true;

#line 320
    }
    else
    {

#line 320
        _S39 = (uv_4.y) < 0.0f;

#line 320
    }

#line 320
    if(_S39)
    {

#line 320
        _S39 = true;

#line 320
    }
    else
    {

#line 320
        _S39 = (uv_4.y) >= 1.0f;

#line 320
    }

#line 320
    if(_S39)
    {

#line 320
        discard_fragment();

#line 320
    }



    int3 _S40 = int3(min(int((&kernelContext_6)->u_0->gradient_0.x) - int(1), int(_S38 * (&kernelContext_6)->u_0->gradient_0.x)), min(int((&kernelContext_6)->u_0->gradient_0.y) - int(1), int(uv_4.y * (&kernelContext_6)->u_0->gradient_0.y)), int(0));

#line 324
    float4 texel_1 = (((&kernelContext_6)->colorTexture_0).read(vec<uint,2>(((_S40)).xy), uint(((_S40)).z)));

#line 324
    float coverage_5;


    if(((&kernelContext_6)->u_0->flags_0.z) > 0.5f)
    {

#line 327
        coverage_5 = clamp(0.5f - sdRoundedRect_0(pixel_3 - (&kernelContext_6)->u_0->clipRect_0.xy, (&kernelContext_6)->u_0->clipRect_0.zw, (&kernelContext_6)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 327
    }
    else
    {

#line 327
        coverage_5 = 1.0f;

#line 327
    }

#line 333
    float a_2 = texel_1.w * coverage_5;
    if(a_2 <= 0.0f)
    {

#line 334
        discard_fragment();

#line 334
    }

#line 334
    pixelOutput_5 _S41 = { float4(texel_1.xyz * float3(a_2) , a_2) };
    return _S41;
}


#line 342
float tileTexel_0(float offset_0, float period_0, float extent_0, float repeats_0, float size_0)
{

#line 342
    bool _S42;

    if(!(period_0 > 0.0f))
    {

#line 344
        _S42 = true;

#line 344
    }
    else
    {

#line 344
        _S42 = !(extent_0 > 0.0f);

#line 344
    }

#line 344
    if(_S42)
    {

#line 344
        _S42 = true;

#line 344
    }
    else
    {

#line 344
        _S42 = size_0 <= 0.0f;

#line 344
    }

#line 344
    if(_S42)
    {

#line 344
        return -1.0f;
    }

#line 345
    float cell_0 = floor(offset_0 / period_0);
    float within_0 = offset_0 - cell_0 * period_0;

#line 346
    float cell_1;

#line 346
    float within_1;


    if(within_0 < 0.0f)
    {

#line 349
        float within_2 = within_0 + period_0;

#line 349
        cell_1 = cell_0 - 1.0f;

#line 349
        within_1 = within_2;

#line 349
    }
    else
    {

#line 350
        if(within_0 >= period_0)
        {

#line 350
            float within_3 = within_0 - period_0;

#line 350
            cell_1 = cell_0 + 1.0f;

#line 350
            within_1 = within_3;

#line 350
        }
        else
        {

#line 350
            cell_1 = cell_0;

#line 350
            within_1 = within_0;

#line 350
        }

#line 349
    }

    if(repeats_0 < 0.5f)
    {

#line 351
        _S42 = cell_1 != 0.0f;

#line 351
    }
    else
    {

#line 351
        _S42 = false;

#line 351
    }

#line 351
    if(_S42)
    {

#line 351
        return -1.0f;
    }

#line 352
    if(within_1 >= extent_0)
    {

#line 352
        _S42 = extent_0 < period_0;

#line 352
    }
    else
    {

#line 352
        _S42 = false;

#line 352
    }

#line 352
    if(_S42)
    {

#line 352
        return -1.0f;
    }

#line 353
    return min(within_1 / extent_0, 1.0f) * size_0;
}


int tileIndex_0(int index_0, int size_1, float wraps_0)
{

#line 357
    int _S43;

    if(wraps_0 > 0.5f)
    {

#line 359
        int _S44 = index_0 % size_1;

#line 359
        int _S45 = (_S44 + size_1) % size_1;

#line 359
        _S43 = _S45;

#line 359
    }
    else
    {

#line 359
        _S43 = clamp(index_0, int(0), size_1 - int(1));

#line 359
    }

#line 359
    return _S43;
}


float4 tileTexelPremultiplied_0(int x_0, int y_0, KernelContext_0 thread* kernelContext_7)
{
    int3 _S46 = int3(x_0, y_0, int(0));

#line 365
    float4 texel_2 = ((kernelContext_7->colorTexture_0).read(vec<uint,2>(((_S46)).xy), uint(((_S46)).z)));
    float _S47 = texel_2.w;

#line 366
    return float4(texel_2.xyz * float3(_S47) , _S47);
}


#line 366
struct pixelOutput_6
{
    float4 output_7 [[color(0)]];
};


#line 377
[[fragment]] pixelOutput_6 tiled_rgba_fragment(float4 position_6 [[position]], DrawUniforms_0 constant* u_8 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_8 [[texture(0)]], texture2d<float, access::sample> colorTexture_8 [[texture(1)]], sampler textureSampler_8 [[sampler(0)]])
{

#line 377
    thread KernelContext_0 kernelContext_8;

#line 377
    (&kernelContext_8)->u_0 = u_8;

#line 377
    (&kernelContext_8)->coverageTexture_0 = coverageTexture_8;

#line 377
    (&kernelContext_8)->colorTexture_0 = colorTexture_8;

#line 377
    (&kernelContext_8)->textureSampler_0 = textureSampler_8;

    float2 pixel_4 = position_6.xy;

    float _S48 = pixel_4.x;

#line 381
    float _S49 = pixel_4.y;

#line 381
    float _S50 = _S48 * u_8->inv0_0.x + _S49 * u_8->inv0_0.y + u_8->inv0_0.z;
    float _S51 = _S48 * u_8->inv1_0.x + _S49 * u_8->inv1_0.y + u_8->inv1_0.z;



    float2 inside_0 = (float2(_S50, _S51) - (u_8->rect_0.xy - u_8->rect_0.zw)) / (u_8->rect_0.zw * float2(2.0f) );
    float _S52 = inside_0.x;

#line 387
    bool _S53;

#line 387
    if(_S52 < 0.0f)
    {

#line 387
        _S53 = true;

#line 387
    }
    else
    {

#line 387
        _S53 = _S52 >= 1.0f;

#line 387
    }

#line 387
    if(_S53)
    {

#line 387
        _S53 = true;

#line 387
    }
    else
    {

#line 387
        _S53 = (inside_0.y) < 0.0f;

#line 387
    }

#line 387
    if(_S53)
    {

#line 387
        _S53 = true;

#line 387
    }
    else
    {

#line 387
        _S53 = (inside_0.y) >= 1.0f;

#line 387
    }

#line 387
    if(_S53)
    {

#line 387
        discard_fragment();

#line 387
    }

    float x_1 = tileTexel_0(_S50 - (&kernelContext_8)->u_0->radii_0.x, (&kernelContext_8)->u_0->radii_0.z, (&kernelContext_8)->u_0->colorA_0.x, (&kernelContext_8)->u_0->colorB_0.x, (&kernelContext_8)->u_0->gradient_0.x);
    if(x_1 < 0.0f)
    {

#line 390
        discard_fragment();

#line 390
    }
    float y_1 = tileTexel_0(_S51 - (&kernelContext_8)->u_0->radii_0.y, (&kernelContext_8)->u_0->radii_0.w, (&kernelContext_8)->u_0->colorA_0.y, (&kernelContext_8)->u_0->colorB_0.y, (&kernelContext_8)->u_0->gradient_0.y);
    if(y_1 < 0.0f)
    {

#line 392
        discard_fragment();

#line 392
    }

    int width_0 = int((&kernelContext_8)->u_0->gradient_0.x);
    int height_0 = int((&kernelContext_8)->u_0->gradient_0.y);
    float fx_0 = x_1 - 0.5f;
    float fy_0 = y_1 - 0.5f;
    float x0_0 = floor(fx_0);
    float y0_0 = floor(fy_0);
    float ax_0 = fx_0 - x0_0;
    float ay_0 = fy_0 - y0_0;
    int _S54 = int(x0_0);

#line 402
    int left_0 = tileIndex_0(_S54, width_0, (&kernelContext_8)->u_0->colorB_0.z);
    int right_0 = tileIndex_0(_S54 + int(1), width_0, (&kernelContext_8)->u_0->colorB_0.z);
    int _S55 = int(y0_0);

#line 404
    int top_0 = tileIndex_0(_S55, height_0, (&kernelContext_8)->u_0->colorB_0.w);
    int bottom_0 = tileIndex_0(_S55 + int(1), height_0, (&kernelContext_8)->u_0->colorB_0.w);

#line 405
    float4 _S56 = tileTexelPremultiplied_0(left_0, top_0, &kernelContext_8);

#line 405
    float4 _S57 = tileTexelPremultiplied_0(right_0, top_0, &kernelContext_8);
    float4 _S58 = float4(ax_0) ;

#line 406
    float4 above_0 = mix(_S56, _S57, _S58);

#line 406
    float4 _S59 = tileTexelPremultiplied_0(left_0, bottom_0, &kernelContext_8);

#line 406
    float4 _S60 = tileTexelPremultiplied_0(right_0, bottom_0, &kernelContext_8);

    float4 filtered_0 = mix(above_0, mix(_S59, _S60, _S58), float4(ay_0) );

    float coverage_6 = (&kernelContext_8)->u_0->colorA_0.w;

#line 410
    float coverage_7;
    if(((&kernelContext_8)->u_0->flags_0.z) > 0.5f)
    {

#line 411
        coverage_7 = coverage_6 * clamp(0.5f - sdRoundedRect_0(pixel_4 - (&kernelContext_8)->u_0->clipRect_0.xy, (&kernelContext_8)->u_0->clipRect_0.zw, (&kernelContext_8)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 411
    }
    else
    {

#line 411
        coverage_7 = coverage_6;

#line 411
    }

#line 417
    float4 result_0 = filtered_0 * float4(coverage_7) ;
    if((result_0.w) <= 0.0f)
    {

#line 418
        discard_fragment();

#line 418
    }

#line 418
    pixelOutput_6 _S61 = { result_0 };
    return _S61;
}


#line 426
float maskParameter_0(float2 local_2, KernelContext_0 thread* kernelContext_9)
{

#line 426
    float dx_3;

    if((kernelContext_9->u_0->flags_0.y) > 1.5f)
    {
        float2 offset_1 = local_2 - kernelContext_9->u_0->gradient_0.xy;

#line 430
        bool beyond_0;



        if((kernelContext_9->u_0->gradient_0.z) > 0.0f)
        {

#line 434
            float _S62 = offset_1.x / kernelContext_9->u_0->gradient_0.z;

#line 434
            beyond_0 = false;

#line 434
            dx_3 = _S62;

#line 434
        }
        else
        {

#line 434
            beyond_0 = (offset_1.x) != 0.0f;

#line 434
            dx_3 = 0.0f;

#line 434
        }

#line 434
        float dy_3;
        if((kernelContext_9->u_0->gradient_0.w) > 0.0f)
        {

#line 435
            dy_3 = offset_1.y / kernelContext_9->u_0->gradient_0.w;

#line 435
        }
        else
        {

#line 435
            if((offset_1.y) != 0.0f)
            {

#line 435
                beyond_0 = true;

#line 435
            }

#line 435
            dy_3 = 0.0f;

#line 435
        }
        if(beyond_0)
        {

#line 436
            dx_3 = 3.00000000549775576e+38f;

#line 436
        }
        else
        {

#line 436
            dx_3 = sqrt(dx_3 * dx_3 + dy_3 * dy_3);

#line 436
        }

#line 436
        return dx_3;
    }
    float2 axis_2 = kernelContext_9->u_0->gradient_0.zw - kernelContext_9->u_0->gradient_0.xy;
    float len2_2 = dot(axis_2, axis_2);
    if(len2_2 <= 0.0f)
    {

#line 440
        dx_3 = 0.0f;

#line 440
    }
    else
    {

#line 440
        dx_3 = dot(local_2 - kernelContext_9->u_0->gradient_0.xy, axis_2) / len2_2;

#line 440
    }

#line 440
    return dx_3;
}


#line 447
float maskOpacity_0(float t_1, KernelContext_0 thread* kernelContext_10)
{
    int count_0 = int(kernelContext_10->u_0->flags_0.w);
    if(t_1 != t_1)
    {

#line 450
        int3 _S63 = int3(count_0 - int(1), int(1), int(0));

#line 450
        return ((kernelContext_10->coverageTexture_0).read(vec<uint,2>(((_S63)).xy), uint(((_S63)).z)).x);
    }

#line 450
    int at_0 = int(-1);

#line 450
    int i_0 = int(0);

    for(;;)
    {

#line 452
        if(i_0 < count_0)
        {
        }
        else
        {

#line 452
            break;
        }
        int3 _S64 = int3(i_0, int(0), int(0));

#line 454
        if(((kernelContext_10->coverageTexture_0).read(vec<uint,2>(((_S64)).xy), uint(((_S64)).z)).x) <= t_1)
        {
        }
        else
        {

#line 454
            break;
        }

#line 452
        int _S65 = i_0 + int(1);

#line 452
        at_0 = i_0;

#line 452
        i_0 = _S65;

#line 452
    }



    if(at_0 < int(0))
    {

#line 456
        int3 _S66 = int3(int(0), int(1), int(0));

#line 456
        return ((kernelContext_10->coverageTexture_0).read(vec<uint,2>(((_S66)).xy), uint(((_S66)).z)).x);
    }

#line 457
    int _S67 = count_0 - int(1);

#line 457
    if(at_0 == _S67)
    {

#line 457
        int3 _S68 = int3(_S67, int(1), int(0));

#line 457
        return ((kernelContext_10->coverageTexture_0).read(vec<uint,2>(((_S68)).xy), uint(((_S68)).z)).x);
    }

#line 458
    int3 _S69 = int3(at_0, int(0), int(0));

#line 458
    float fromOffset_0 = ((kernelContext_10->coverageTexture_0).read(vec<uint,2>(((_S69)).xy), uint(((_S69)).z)).x);
    int _S70 = at_0 + int(1);

#line 459
    int3 _S71 = int3(_S70, int(0), int(0));
    int3 _S72 = int3(at_0, int(1), int(0));

#line 460
    float opacityFrom_0 = ((kernelContext_10->coverageTexture_0).read(vec<uint,2>(((_S72)).xy), uint(((_S72)).z)).x);
    int3 _S73 = int3(_S70, int(1), int(0));
    return opacityFrom_0 + (((kernelContext_10->coverageTexture_0).read(vec<uint,2>(((_S73)).xy), uint(((_S73)).z)).x) - opacityFrom_0) * ((t_1 - fromOffset_0) / (((kernelContext_10->coverageTexture_0).read(vec<uint,2>(((_S71)).xy), uint(((_S71)).z)).x) - fromOffset_0));
}


#line 462
struct pixelOutput_7
{
    float4 output_8 [[color(0)]];
};


#line 473
[[fragment]] pixelOutput_7 opacity_mask_composite(float4 position_7 [[position]], DrawUniforms_0 constant* u_9 [[buffer(0)]], texture2d<float, access::sample> coverageTexture_9 [[texture(0)]], texture2d<float, access::sample> colorTexture_9 [[texture(1)]], sampler textureSampler_9 [[sampler(0)]])
{

#line 473
    thread KernelContext_0 kernelContext_11;

#line 473
    (&kernelContext_11)->u_0 = u_9;

#line 473
    (&kernelContext_11)->coverageTexture_0 = coverageTexture_9;

#line 473
    (&kernelContext_11)->colorTexture_0 = colorTexture_9;

#line 473
    (&kernelContext_11)->textureSampler_0 = textureSampler_9;

    float2 pixel_5 = position_7.xy;

    float _S74 = pixel_5.x;

#line 477
    float _S75 = pixel_5.y;

#line 476
    float2 local_3 = float2(_S74 * u_9->inv0_0.x + _S75 * u_9->inv0_0.y + u_9->inv0_0.z, _S74 * u_9->inv1_0.x + _S75 * u_9->inv1_0.y + u_9->inv1_0.z);

#line 482
    float edge_0 = clamp(0.5f - sdRoundedRect_0(local_3 - u_9->rect_0.xy, u_9->rect_0.zw, float4(0.0f, 0.0f, 0.0f, 0.0f)) * u_9->inv0_0.w, 0.0f, 1.0f);
    if(edge_0 <= 0.0f)
    {

#line 483
        discard_fragment();

#line 483
    }

    int3 _S76 = int3(int2(pixel_5), int(0));

#line 485
    float4 texel_3 = (((&kernelContext_11)->colorTexture_0).read(vec<uint,2>(((_S76)).xy), uint(((_S76)).z)));
    if((texel_3.w) <= 0.0f)
    {

#line 486
        discard_fragment();

#line 486
    }

    float _S77 = (&kernelContext_11)->u_0->colorA_0.w * edge_0;

#line 488
    float _S78 = maskParameter_0(local_3, &kernelContext_11);

#line 488
    float _S79 = maskOpacity_0(_S78, &kernelContext_11);

#line 488
    float alpha_2 = _S77 * _S79;

#line 488
    float alpha_3;
    if(((&kernelContext_11)->u_0->flags_0.z) > 0.5f)
    {

#line 489
        alpha_3 = alpha_2 * clamp(0.5f - sdRoundedRect_0(pixel_5 - (&kernelContext_11)->u_0->clipRect_0.xy, (&kernelContext_11)->u_0->clipRect_0.zw, (&kernelContext_11)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 489
    }
    else
    {

#line 489
        alpha_3 = alpha_2;

#line 489
    }

#line 494
    if(alpha_3 <= 0.0f)
    {

#line 494
        discard_fragment();

#line 494
    }

#line 494
    pixelOutput_7 _S80 = { texel_3 * float4(alpha_3)  };

    return _S80;
}

