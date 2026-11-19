package com.jkjakub1.r34downloader

import android.content.Intent
import android.os.Bundle
import android.widget.Button
import android.widget.CheckBox
import android.widget.EditText
import android.widget.RadioButton
import androidx.appcompat.app.AppCompatActivity
import androidx.core.widget.doAfterTextChanged
import com.jkjakub1.r34downloader.data.Settings
import java.text.DecimalFormat

class SettingsActivity : AppCompatActivity() {

    private lateinit var radioApi: RadioButton
    private lateinit var radioHtml: RadioButton
    private lateinit var userInput: EditText
    private lateinit var keyInput: EditText
    private lateinit var blacklistInput: EditText
    private lateinit var enableLimit: CheckBox
    private lateinit var sizeInput: EditText
    private lateinit var saveButton: Button
    private lateinit var logsButton: Button

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_settings)

        radioApi = findViewById(R.id.radio_api)
        radioHtml = findViewById(R.id.radio_html)
        userInput = findViewById(R.id.user_id)
        keyInput = findViewById(R.id.api_key)
        blacklistInput = findViewById(R.id.blacklist_tags)
        enableLimit = findViewById(R.id.enable_limit)
        sizeInput = findViewById(R.id.size_mb)
        saveButton = findViewById(R.id.btn_save)
        logsButton = findViewById(R.id.btn_logs)

        radioApi.isChecked = Settings.isApi
        radioHtml.isChecked = !Settings.isApi
        userInput.setText(Settings.userId)
        keyInput.setText(Settings.apiKey)
        blacklistInput.setText(Settings.blacklistedTags)
        enableLimit.isChecked = Settings.enableFileSizeLimit
        sizeInput.setText(DecimalFormat("0.##").format(if (Settings.maxFileSizeMB > 0) Settings.maxFileSizeMB else 50.0))
        sizeInput.isEnabled = Settings.enableFileSizeLimit

        radioApi.setOnCheckedChangeListener { _, checked ->
            if (checked) Settings.isApi = true
        }
        radioHtml.setOnCheckedChangeListener { _, checked ->
            if (checked) Settings.isApi = false
        }

        userInput.doAfterTextChanged { Settings.userId = it?.toString().orEmpty() }
        keyInput.doAfterTextChanged { Settings.apiKey = it?.toString().orEmpty() }
        blacklistInput.doAfterTextChanged { Settings.blacklistedTags = it?.toString().orEmpty() }

        enableLimit.setOnCheckedChangeListener { _, checked ->
            Settings.enableFileSizeLimit = checked
            sizeInput.isEnabled = checked
        }

        sizeInput.doAfterTextChanged { text ->
            val value = text?.toString()?.replace(',', '.')?.toDoubleOrNull()
            if (value != null) Settings.maxFileSizeMB = value
        }

        saveButton.setOnClickListener {
            Settings.save(this)
            finish()
        }

        logsButton.setOnClickListener {
            startActivity(Intent(this, LogsActivity::class.java))
        }
    }
}
