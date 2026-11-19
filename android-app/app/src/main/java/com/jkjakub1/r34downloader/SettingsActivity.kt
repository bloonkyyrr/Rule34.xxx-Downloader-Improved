package com.jkjakub1.r34downloader

import android.content.Intent
import android.os.Bundle
import android.widget.Button
import android.widget.CheckBox
import android.widget.EditText
import android.widget.TextView
import androidx.activity.result.contract.ActivityResultContracts
import androidx.appcompat.app.AppCompatActivity
import androidx.core.widget.doAfterTextChanged
import com.jkjakub1.r34downloader.data.Settings
import com.jkjakub1.r34downloader.services.MediaSink
import java.text.DecimalFormat

class SettingsActivity : AppCompatActivity() {

    private lateinit var userInput: EditText
    private lateinit var keyInput: EditText
    private lateinit var blacklistInput: EditText
    private lateinit var enableLimit: CheckBox
    private lateinit var sizeInput: EditText
    private lateinit var saveButton: Button
    private lateinit var logsButton: Button
    private lateinit var folderValue: TextView

    private val folderPicker =
        registerForActivityResult(ActivityResultContracts.StartActivityForResult()) { result ->
            if (result.resultCode != RESULT_OK) return@registerForActivityResult
            val uri = result.data?.data ?: return@registerForActivityResult
            try {
                contentResolver.takePersistableUriPermission(
                    uri,
                    Intent.FLAG_GRANT_READ_URI_PERMISSION or Intent.FLAG_GRANT_WRITE_URI_PERMISSION
                )
            } catch (_: SecurityException) {
                // Some providers only grant access for this session; the folder still works now.
            }
            Settings.downloadTreeUri = uri.toString()
            Settings.saveDownloadFolder(this)
            updateFolderValue()
        }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_settings)

        userInput = findViewById(R.id.user_id)
        keyInput = findViewById(R.id.api_key)
        blacklistInput = findViewById(R.id.blacklist_tags)
        enableLimit = findViewById(R.id.enable_limit)
        sizeInput = findViewById(R.id.size_mb)
        saveButton = findViewById(R.id.btn_save)
        logsButton = findViewById(R.id.btn_logs)
        folderValue = findViewById(R.id.folder_value)

        userInput.setText(Settings.userId)
        keyInput.setText(Settings.apiKey)
        blacklistInput.setText(Settings.blacklistedTags)
        enableLimit.isChecked = Settings.enableFileSizeLimit
        sizeInput.setText(DecimalFormat("0.##").format(if (Settings.maxFileSizeMB > 0) Settings.maxFileSizeMB else 50.0))
        sizeInput.isEnabled = Settings.enableFileSizeLimit
        updateFolderValue()

        findViewById<Button>(R.id.btn_choose_folder).setOnClickListener { pickFolder() }
        findViewById<Button>(R.id.btn_reset_folder).setOnClickListener {
            Settings.downloadTreeUri = ""
            Settings.saveDownloadFolder(this)
            updateFolderValue()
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

    private fun pickFolder() {
        val intent = Intent(Intent.ACTION_OPEN_DOCUMENT_TREE).apply {
            addFlags(
                Intent.FLAG_GRANT_READ_URI_PERMISSION or
                    Intent.FLAG_GRANT_WRITE_URI_PERMISSION or
                    Intent.FLAG_GRANT_PERSISTABLE_URI_PERMISSION
            )
        }

        try {
            folderPicker.launch(intent)
        } catch (e: Exception) {
            folderValue.text = "This device has no folder picker"
        }
    }

    private fun updateFolderValue() {
        folderValue.text = MediaSink.customLocationLabel()
    }
}
